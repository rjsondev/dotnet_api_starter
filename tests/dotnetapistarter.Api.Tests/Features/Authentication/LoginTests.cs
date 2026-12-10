using dotnetapistarter.Api.Tests.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace dotnetapistarter.Api.Tests.Features.Authentication;

public class LoginTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/auth/";

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkAndAccessToken()
    {
        // Arrange
        await SeedUserAsync();

        var request = new
        {
            username = "testuser",
            password = "TestPassword123!"
        };

        // Act
        var response = await Client.PostAsJsonAsync($"{_baseUrl}login", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal("User logged in successfully.", root.GetProperty("message").GetString());

        var data = root.GetProperty("data");
        var accessToken = data.GetProperty("accessToken").GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.True(data.GetProperty("expiresAtUtc").GetDateTime() > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        await SeedUserAsync();

        var request = new
        {
            username = "testuser",
            password = "WrongPassword123!"
        };

        var response = await Client.PostAsJsonAsync($"{_baseUrl}login", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithNonExistingUsername_ReturnsUnauthorized()
    {
        var request = new
        {
            username = "unknownuser",
            password = "UnauthorizedPassword123!"
        };

        var response = await Client.PostAsJsonAsync($"{_baseUrl}login", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
