using DotnetApiTemplate.Infrastructure.Authentication;

namespace DotnetApiTemplate.InfrastructureTests.Authentication;

public class BCryptPasswordHasherTests
{
    private readonly BCryptPasswordHasher _passwordHasher;

    public BCryptPasswordHasherTests()
    {
        _passwordHasher = new BCryptPasswordHasher();
    }

    [Fact]
    public void HashPassword_WithValidPassword_ReturnsHash()
    {
        // Arrange
        const string password = "Password123!";

        // Act
        var hash = _passwordHasher.HashPassword(password);

        // Assert
        Assert.NotNull(hash);
        Assert.NotEmpty(hash);
        Assert.NotEqual(password, hash);
    }

    [Fact]
    public void HashPassword_WithSamePassword_ReturnsDifferentHashes()
    {
        // Arrange
        const string password = "Password123!";

        // Act
        var firstHash = _passwordHasher.HashPassword(password);
        var secondHash = _passwordHasher.HashPassword(password);

        // Assert
        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void VerifyPassword_WithCorrectPassword_ReturnsTrue()
    {
        // Arrange
        const string password = "Password123!";
        var hash = _passwordHasher.HashPassword(password);

        // Act
        var result = _passwordHasher.VerifyPassword(password, hash);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void VerifyPassword_WithIncorrectPassword_ReturnsFalse()
    {
        // Arrange
        const string password = "Password123!";
        const string incorrectPassword = "WrongPassword123!";

        var hash = _passwordHasher.HashPassword(password);

        // Act
        var result = _passwordHasher.VerifyPassword(incorrectPassword, hash);

        // Assert
        Assert.False(result);
    }
}
