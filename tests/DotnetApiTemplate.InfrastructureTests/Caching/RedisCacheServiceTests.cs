using DotnetApiTemplate.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;
using StackExchange.Redis;
using System.Text;
using System.Text.Json;

namespace DotnetApiTemplate.InfrastructureTests.Caching;

public class RedisCacheServiceTests
{
    private readonly Mock<IDistributedCache> _distributedCache;
    private readonly Mock<IConnectionMultiplexer> _connectionMultiplexer;
    private readonly Mock<IDatabase> _database;
    private readonly Mock<ILogger<RedisCacheService>> _logger;

    private readonly RedisCacheService _redisCacheService;

    public RedisCacheServiceTests()
    {
        _distributedCache = new Mock<IDistributedCache>();
        _connectionMultiplexer = new Mock<IConnectionMultiplexer>();
        _database = new Mock<IDatabase>();
        _logger = new Mock<ILogger<RedisCacheService>>();

        _connectionMultiplexer
            .Setup(x => x.GetDatabase(
                It.IsAny<int>(),
                It.IsAny<object>()))
            .Returns(_database.Object);

        _redisCacheService = new RedisCacheService(_distributedCache.Object, _connectionMultiplexer.Object, _logger.Object);
    }

    [Fact]
    public async Task GetAsync_WithExistingKey_ReturnsCachedValue()
    {
        // Arrange
        const string key = "products:all";

        var expected = new TestProduct
        {
            Id = 1,
            Name = "Test Product"
        };

        var json = """{"id":1,"name":"Test Product"}""";
        var bytes = Encoding.UTF8.GetBytes(json);

        _distributedCache
            .Setup(x => x.GetAsync(key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytes);

        // Act
        var result = await _redisCacheService.GetAsync<TestProduct>(key);

        // Assert
        Assert.True(result.IsAvailable);
        Assert.NotNull(result.Value);
        Assert.Equal(expected.Id, result.Value.Id);
        Assert.Equal(expected.Name, result.Value.Name);
    }

    [Fact]
    public async Task GetAsync_WithMissingKey_ReturnsDefaultValue()
    {
        // Arrange
        _distributedCache
            .Setup(x => x.GetAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        // Act
        var result = await _redisCacheService.GetAsync<TestProduct>("missing:key");

        // Assert
        Assert.True(result.IsAvailable);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetAsync_WithRedisConnectionException_ReturnsUnavailable()
    {
        // Arrange
        _distributedCache
            .Setup(x => x.GetAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis unavailable"));

        // Act
        var result = await _redisCacheService.GetAsync<TestProduct>("products:all");

        // Assert
        Assert.False(result.IsAvailable);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetAsync_WithInvalidJson_ThrowsJsonException()
    {
        // Arrange
        var bytes = Encoding.UTF8.GetBytes("{invalid-json}");

        _distributedCache
            .Setup(x => x.GetAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytes);

        // Act & Assert
        await Assert.ThrowsAsync<JsonException>(
            () => _redisCacheService.GetAsync<TestProduct>("products:all"));
    }

    [Fact]
    public async Task SetAsync_WithValidValue_ReturnsTrue()
    {
        // Arrange
        var product = new TestProduct
        {
            Id = 1,
            Name = "Test Product"
        };

        _distributedCache
            .Setup(x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _redisCacheService.SetAsync("products:all", product, TimeSpan.FromMinutes(5));

        // Assert
        Assert.True(result);

        _distributedCache.Verify(x => x.SetAsync("products:all",
            It.Is<byte[]>(bytes => Encoding.UTF8.GetString(bytes).Contains("Test Product")),
            It.Is<DistributedCacheEntryOptions>(options => options.AbsoluteExpirationRelativeToNow == TimeSpan.FromMinutes(5)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SetAsync_WithRedisTimeoutException_ReturnsFalse()
    {
        // Arrange
        _distributedCache
            .Setup(x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RedisTimeoutException("Redis timeout", CommandStatus.Unknown));

        // Act
        var result = await _redisCacheService.SetAsync("products:all",
            new TestProduct { Id = 1, Name = "Test" },
            TimeSpan.FromMinutes(5));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task RemoveAsync_WithValidKey_ReturnsTrue()
    {
        // Arrange
        _distributedCache
            .Setup(x => x.RemoveAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _redisCacheService.RemoveAsync("products:all");

        // Assert
        Assert.True(result);

        _distributedCache.Verify(x => x.RemoveAsync("products:all",
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_WithRedisConnectionException_ReturnsFalse()
    {
        // Arrange
        _distributedCache
            .Setup(x => x.RemoveAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis unavailable"));

        // Act
        var result = await _redisCacheService.RemoveAsync("products:all");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task IsAvailableAsync_WhenRedisResponds_ReturnsTrue()
    {
        // Arrange
        _database
            .Setup(x => x.PingAsync(It.IsAny<CommandFlags>()))
            .ReturnsAsync(TimeSpan.FromMilliseconds(10));

        // Act
        var result = await _redisCacheService.IsAvailableAsync();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task IsAvailableAsync_WhenRedisUnavailable_ReturnsFalse()
    {
        // Arrange
        _database
            .Setup(x => x.PingAsync(It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis unavailable"));

        // Act
        var result = await _redisCacheService.IsAvailableAsync();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task GetAsync_WhenRedisTimeoutOccurs_ReturnsUnavailable()
    {
        // Arrange
        const string key = "products:all";

        _distributedCache
            .Setup(x => x.GetAsync(key, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RedisTimeoutException("Redis timeout", CommandStatus.Unknown));

        // Act
        var result = await _redisCacheService.GetAsync<string>(key);

        // Assert
        Assert.False(result.IsAvailable);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task SetAsync_WhenRedisConnectionFails_ReturnsFalse()
    {
        // Arrange
        const string key = "products:all";

        _distributedCache
            .Setup(x => x.SetAsync(
                key,
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis unavailable"));

        // Act
        var result = await _redisCacheService.SetAsync(key, "test", TimeSpan.FromMinutes(5));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task RemoveAsync_WhenRedisTimeoutOccurs_ReturnsFalse()
    {
        // Arrange
        const string key = "products:all";

        _distributedCache
            .Setup(x => x.RemoveAsync(key, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RedisTimeoutException("Redis timeout", CommandStatus.Unknown));

        // Act
        var result = await _redisCacheService.RemoveAsync(key);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task IsAvailableAsync_WhenRedisTimeoutOccurs_ReturnsFalse()
    {
        // Arrange
        _database
            .Setup(x => x.PingAsync(It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisTimeoutException("Redis timeout", CommandStatus.Unknown));

        // Act
        var result = await _redisCacheService.IsAvailableAsync();

        // Assert
        Assert.False(result);
    }

    private sealed class TestProduct
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
