using dotnetapistarter.Api.Tests.Common;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace dotnetapistarter.Api.Tests.Features.Products;

public class CreateProductTests : IntegrationTestBase
{
    [Fact]
    public async Task CreateProduct_WithValidRequest_ReturnsCreatedAndPersistsProduct()
    {
        var createdById = await SeedUserAsync();

        // Arrange
        var request = new
        {
            sku = "TEST-001",
            barcode = "1234567890123",
            name = "Test Product",
            description = "Integration test product",
            unitPrice = 100.00m,
            reorderlevel = 10,
            createdById
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/product/", request);

        var responseBody = await response.Content.ReadAsStringAsync();

        // Assert HTTP response
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        Assert.True(root.GetProperty("success").GetBoolean());

        Assert.Equal("Product created successfully.", root.GetProperty("message").GetString());

        var data = root.GetProperty("data");

        var productId = data.GetProperty("id").GetInt32();

        Assert.True(productId > 0);

        // Assert database persistence
        await ExecuteDbContextAsync(async dbContext =>
        {
            var product = await dbContext.Product.AsNoTracking().FirstOrDefaultAsync(x => x.Id == productId);

            Assert.NotNull(product);

            Assert.Equal("TEST-001", product.Sku);
            Assert.Equal("Test Product", product.Name);
            Assert.Equal(100.00m, product.UnitPrice);
            Assert.Equal(10, product.ReorderLevel);
        });
    }

    [Fact]
    public async Task CreateProduct_WithMissingSku_ReturnsBadRequest()
    {
        var createdById = await SeedUserAsync();

        var request = new
        {
            sku = "",
            barcode = "1234567890123",
            name = "Test Product",
            description = "Integration test product",
            unitPrice = 100.00m,
            reorderlevel = 10,
            createdById
        };

        var response = await Client.PostAsJsonAsync("/api/product/", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithMissingName_ReturnsBadRequest()
    {
        var createdById = await SeedUserAsync();

        var request = new
        {
            sku = "TEST-002",
            barcode = "1234567890124",
            name = "",
            description = "Integration test product",
            unitPrice = 100.00m,
            reorderlevel = 10,
            createdById
        };

        var response = await Client.PostAsJsonAsync("/api/product/", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithNegativeUnitPrice_ReturnsBadRequest()
    {
        var createdById = await SeedUserAsync();

        var request = new
        {
            sku = "TEST-003",
            barcode = "1234567890125",
            name = "Test Product",
            description = "Integration test product",
            unitPrice = -100.00m,
            reorderlevel = 10,
            createdById
        };

        var response = await Client.PostAsJsonAsync("/api/product/", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithDuplicateSku_ReturnsConflict()
    {
        var createdById = await SeedUserAsync();

        var firstRequest = new
        {
            sku = "TEST-DUPLICATE",
            barcode = "1111111111111",
            name = "First Product",
            description = "First product",
            unitPrice = 100m,
            reorderlevel = 10,
            createdById
        };

        var secondRequest = new
        {
            sku = "TEST-DUPLICATE",
            barcode = "2222222222222",
            name = "Second Product",
            description = "Duplicate SKU",
            unitPrice = 200m,
            reorderlevel = 5,
            createdById
        };

        var firstResponse = await Client.PostAsJsonAsync(
            "/api/product/", firstRequest);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        var secondResponse = await Client.PostAsJsonAsync(
            "/api/product/", secondRequest);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }
}
