using dotnetapistarter.Api.Tests.Common;
using System.Net;
using System.Text.Json;

namespace dotnetapistarter.Api.Tests.Features.Products;

public class GetProductsTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/product/";

    [Fact]
    public async Task GetProducts_WithExistingProducts_ReturnsProducts()
    {
        // Arrange
        var createdById = await SeedUserAsync();

        await SeedProductsAsync(createdById, 3);

        // Act
        var response = await Client.GetAsync(_baseUrl);

        var responseBody = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        Assert.True(root.GetProperty("success").GetBoolean());

        Assert.Equal("Products retrieved successfully.", root.GetProperty("message").GetString());

        var data = root.GetProperty("data");

        var products = data.GetProperty("products");

        Assert.Equal(3, products.GetArrayLength());

        Assert.True(data.GetProperty("cacheStatus").GetString() != null);
    }

    [Fact]
    public async Task GetProducts_WithNoProducts_ReturnsEmptyCollection()
    {
        // Act
        var response = await Client.GetAsync(_baseUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var products = document.RootElement
            .GetProperty("data")
            .GetProperty("products");

        Assert.Equal(0, products.GetArrayLength());
    }

    [Fact]
    public async Task GetProductsPaged_WithExistingProducts_ReturnsPagedProducts()
    {
        // Arrange
        var createdById = await SeedUserAsync();

        await SeedProductsAsync(createdById, 5);

        // Act
        var response = await Client.GetAsync($"{_baseUrl}paged?pageNumber=1&pageSize=2");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var data = document.RootElement.GetProperty("data");

        Assert.Equal(1, data.GetProperty("pageNumber").GetInt32());
        Assert.Equal(2, data.GetProperty("pageSize").GetInt32());
        Assert.Equal(5, data.GetProperty("totalCount").GetInt32());

        var items = data.GetProperty("items");

        Assert.Equal(2, items.GetArrayLength());
    }
}
