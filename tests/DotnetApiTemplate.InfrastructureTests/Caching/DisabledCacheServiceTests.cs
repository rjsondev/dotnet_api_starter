using DotnetApiTemplate.Infrastructure.Caching;

namespace DotnetApiTemplate.InfrastructureTests.Caching;

public class DisabledCacheServiceTests
{
    private readonly DisabledCacheService _service = new();

    [Fact]
    public async Task IsAvailableAsync_ReturnsFalse()
    {
        Assert.False(await _service.IsAvailableAsync());
    }

    [Fact]
    public async Task GetAsync_ReturnsUnavailableResult()
    {
        var result = await _service.GetAsync<string>("products:all");

        Assert.False(result.IsAvailable);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task SetAsync_ReturnsFalse()
    {
        var result = await _service.SetAsync("products:all", "value", TimeSpan.FromMinutes(5));

        Assert.False(result);
    }

    [Fact]
    public async Task RemoveAsync_ReturnsFalse()
    {
        var result = await _service.RemoveAsync("products:all");

        Assert.False(result);
    }
}
