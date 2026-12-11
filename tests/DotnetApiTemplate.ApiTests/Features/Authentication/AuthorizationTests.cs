using DotnetApiTemplate.ApiTests.Common;
using DotnetApiTemplate.Application.Common.Interfaces;
using DotnetApiTemplate.Domain.Entities;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;

namespace DotnetApiTemplate.ApiTests.Features.Authentication;

public class AuthorizationTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/product/";

    [Fact]
    public async Task GetProductsAuth_WithoutToken_ReturnsUnauthorized()
    {
        // Act
        var response = await Client.GetAsync($"{_baseUrl}auth");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProductsAuth_WithRegularRole_ReturnsOk()
    {
        // Arrange
        var userId = await SeedUserAsync();
        await SeedRegularRoleAsync();

        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await dbContext.User.FirstAsync(x => x.Id == userId);

        var role = await dbContext.Role.FirstAsync(x => x.Name == "Regular");

        dbContext.UserRole.Add(new UserRole
        {
            UserId = userId,
            RoleId = role.Id
        });

        await dbContext.SaveChangesAsync();

        var jwtTokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        // Generate JWT
        var token = jwtTokenService.GenerateToken(
            user.Id,
            user.Username,
            new[] { "Regular" });

        Client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.AccessToken);

        // Act
        var response = await Client.GetAsync($"{_baseUrl}auth");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetProductsAuth_WithSalesRole_ReturnsOk()
    {
        // Arrange
        var userId = await SeedUserAsync();
        await SeedRoleAsync("Sales");

        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await dbContext.User.FirstAsync(x => x.Id == userId);

        var role = await dbContext.Role.FirstAsync(x => x.Name == "Sales");

        dbContext.UserRole.Add(new UserRole
        {
            UserId = userId,
            RoleId = role.Id
        });

        await dbContext.SaveChangesAsync();

        var jwtTokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var token = jwtTokenService.GenerateToken(
            user.Id,
            user.Username,
            new[] { "Sales" });

        Client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.AccessToken);

        // Act
        var response = await Client.GetAsync($"{_baseUrl}auth");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetProductsAuth_WithAdminRole_ReturnsForbidden()
    {
        var userId = await SeedUserAsync();

        await SeedRoleAsync("Admin");

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await dbContext.User.FindAsync(userId);
        var role = await dbContext.Role.FirstAsync(r => r.Name == "Admin");

        dbContext.UserRole.Add(new UserRole
        {
            UserId = user!.Id,
            RoleId = role.Id
        });

        await dbContext.SaveChangesAsync();

        var tokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var token = tokenService.GenerateToken(userId, user.Username, new[] { "Admin" });

        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token.AccessToken);

        var response = await Client.GetAsync($"{_baseUrl}auth");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
