using DotnetApiTemplate.ApiTests.Common;
using DotnetApiTemplate.Api.Common.Responses;
using DotnetApiTemplate.Application.Features.Authentication.Commands.Register;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace DotnetApiTemplate.ApiTests.Features.Authentication;

public class RegisterTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/auth/";

    [Fact]
    public async Task Register_WithValidData_ReturnsOk()
    {
        // Arrange
        await SeedRegularRoleAsync();

        var command = new RegisterCommand(
            "newuser",
            "newuser@email.com",
            "Password123!"
        );

        // Act
        var response = await Client.PostAsJsonAsync($"{_baseUrl}register", command);

        var result = await response.Content.ReadFromJsonAsync<ResponseResult<RegisterResult>>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.True(result.Data.UserId > 0);
        Assert.Equal("newuser", result.Data.Username);
        Assert.Equal("newuser@email.com", result.Data.Email);

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await dbContext.User
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == "newuser");

        Assert.NotNull(user);
        Assert.NotEqual("Password123!", user.PasswordHash);
        Assert.Single(user.UserRoles);
        Assert.Equal("Regular", user.UserRoles.First().Role.Name);
    }

    [Fact]
    public async Task Register_WithDuplicateUsername_ReturnsConflict()
    {
        // Arrange
        await SeedRegularRoleAsync();
        await SeedUserAsync();

        var command = new RegisterCommand(
            "testuser",
            "another@email.com",
            "Password123!"
        );

        // Act
        var response = await Client.PostAsJsonAsync($"{_baseUrl}register", command);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsConflict()
    {
        // Arrange
        await SeedRegularRoleAsync();
        await SeedUserAsync();

        var command = new RegisterCommand(
            "anotheruser",
            "testemail@email.com",
            "Password123!"
        );

        // Act
        var response = await Client.PostAsJsonAsync($"{_baseUrl}register", command);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("", "valid@email.com", "Password123!")]
    [InlineData("newuser", "invalid-email", "Password123!")]
    [InlineData("newuser", "valid@email.com", "123")]
    public async Task Register_WithInvalidData_ReturnsBadRequest(
        string username,
        string email,
        string password)
    {
        // Arrange
        var command = new RegisterCommand(username, email, password);

        // Act
        var response = await Client.PostAsJsonAsync($"{_baseUrl}register", command);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
