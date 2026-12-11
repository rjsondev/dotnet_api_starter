using DotnetApiTemplate.ApiTests.Common;
using System.Net;
using System.Net.Http.Json;

namespace DotnetApiTemplate.ApiTests.Features.Authentication;

public class RateLimitingTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/auth/";

    [Fact]
    public async Task Login_WhenLimitExceeded_ReturnsTooManyRequests()
    {
        // Arrange
        var request = new
        {
            username = "unknownuser",
            password = "WrongPassword123!"
        };

        HttpResponseMessage response = null!;

        // Act
        for (var i = 0; i < 6; i++)
        {
            response = await Client.PostAsJsonAsync($"{_baseUrl}login", request);
        }

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }
}
