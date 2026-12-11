using DotnetApiTemplate.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace DotnetApiTemplate.InfrastructureTests.Authentication;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwtOptions;

    public JwtTokenServiceTests()
    {
        _jwtOptions = new JwtOptions
        {
            Issuer = "DotnetApiTemplate.Api",
            Audience = "DotnetApiTemplate.Web",
            Key = "ThisIsATestSigningKeyAtLeast32BytesLong!",
            ExpirationMinutes = 30
        };

        _jwtTokenService = new JwtTokenService(Options.Create(_jwtOptions));
    }

    [Fact]
    public void GenerateToken_WithValidData_ReturnsAccessToken()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";
        var roles = new[] { "Regular" };

        // Act
        var result = _jwtTokenService.GenerateToken(userId, username, roles);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.AccessToken);
        Assert.True(result.AccessToken.Length > 0);
    }

    [Fact]
    public void GenerateToken_WithValidData_ContainsCorrectUserClaims()
    {
        // Arrange
        var userId = 1;
        var username = "testuser";

        // Act
        var result = _jwtTokenService.GenerateToken(userId, username, new[] { "Regular" });

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        // Assert
        Assert.Equal(
            userId.ToString(),
            token.Claims.First(c =>
                c.Type == ClaimTypes.NameIdentifier).Value);

        Assert.Equal(
            username,
            token.Claims.First(c =>
                c.Type == ClaimTypes.Name).Value);
    }

    [Fact]
    public void GenerateToken_WithMultipleRoles_ContainsAllRoles()
    {
        // Arrange
        var roles = new[] { "Regular", "Sales", "InventoryManager" };

        // Act
        var result = _jwtTokenService.GenerateToken(1, "testuser", roles);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        // Assert
        var tokenRoles = token.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToArray();

        Assert.Equal(3, tokenRoles.Length);
        Assert.Contains("Regular", tokenRoles);
        Assert.Contains("Sales", tokenRoles);
        Assert.Contains("InventoryManager", tokenRoles);
    }

    [Fact]
    public void GenerateToken_WithDuplicateRoles_RemovesDuplicates()
    {
        // Arrange
        var roles = new[] { "Regular", "Sales", "Regular", "sales" };

        // Act
        var result = _jwtTokenService.GenerateToken(1, "testuser", roles);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        // Assert
        var tokenRoles = token.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToArray();

        Assert.Equal(2, tokenRoles.Length);
        Assert.Contains("Regular", tokenRoles);
        Assert.Contains("Sales", tokenRoles);
    }

    [Fact]
    public void GenerateToken_UsesConfiguredIssuerAndAudience()
    {
        // Arrange & Act
        var result = _jwtTokenService.GenerateToken(1, "testuser", new[] { "Regular" });

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        // Assert
        Assert.Equal(_jwtOptions.Issuer, token.Issuer);
        Assert.Contains(_jwtOptions.Audience, token.Audiences);
    }

    [Fact]
    public void GenerateToken_SetsCorrectExpiration()
    {
        // Arrange
        var beforeGeneration = DateTime.UtcNow;

        // Act
        var result = _jwtTokenService.GenerateToken(1, "testuser", new[] { "Regular" });

        var afterGeneration = DateTime.UtcNow;

        // Assert
        var expectedMinimum = beforeGeneration.AddMinutes(_jwtOptions.ExpirationMinutes);

        var expectedMaximum = afterGeneration.AddMinutes(_jwtOptions.ExpirationMinutes);

        Assert.InRange(result.ExpiresAtUtc, expectedMinimum, expectedMaximum);
    }

    [Fact]
    public void GenerateToken_WithValidData_PassesTokenValidation()
    {
        // Arrange
        var result = _jwtTokenService.GenerateToken(1, "testuser", new[] { "Regular" });

        var handler = new JwtSecurityTokenHandler();

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _jwtOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = _jwtOptions.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key)),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Act
        var principal = handler.ValidateToken(
            result.AccessToken,
            validationParameters,
            out var validatedToken);

        // Assert
        Assert.NotNull(principal);
        Assert.IsType<JwtSecurityToken>(validatedToken);

        Assert.Equal("testuser", principal.Identity!.Name);

        Assert.Contains(principal.Claims, 
            c => c.Type == ClaimTypes.Role && c.Value == "Regular");
    }
}
