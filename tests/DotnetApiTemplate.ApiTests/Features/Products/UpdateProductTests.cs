using DotnetApiTemplate.ApiTests.Common;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace DotnetApiTemplate.ApiTests.Features.Products;

public class UpdateProductTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/product/";

    [Fact]
    public async Task UpdateProduct_WithValidRequest_ReturnsOkAndPersistsChanges()
    {
        // Arrange
        var createdById = await SeedUserAsync();

        await SeedProductsAsync(createdById, 1);

        int productId;

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var product = await dbContext.Product.FirstAsync(x => x.Sku == "TEST-001");

            productId = product.Id;
        }

        var request = new
        {
            id = productId,
            sku = "TEST-001",
            barcode = "9876543210123",
            name = "Updated Product",
            description = "Updated description",
            unitPrice = 250.00m,
            reorderlevel = 20,
            modifiedById = createdById
        };

        // Act
        var response = await Client.PutAsJsonAsync($"{_baseUrl}{productId}", request);

        // Assert HTTP response
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Assert database persistence
        await ExecuteDbContextAsync(async dbContext =>
        {
            var updatedProduct = await dbContext.Product
                .AsNoTracking()
                .FirstAsync(x => x.Id == productId);

            Assert.Equal("TEST-001", updatedProduct.Sku);
            Assert.Equal("9876543210123", updatedProduct.BarCode);
            Assert.Equal("Updated Product", updatedProduct.Name);
            Assert.Equal("Updated description", updatedProduct.Description);
            Assert.Equal(250.00m, updatedProduct.UnitPrice);
            Assert.Equal(20, updatedProduct.ReorderLevel);
        });
    }

    [Fact]
    public async Task UpdateProduct_WithNonExistingId_ReturnsNotFound()
    {
        var createdById = await SeedUserAsync();

        var request = new
        {
            id = 9999,
            sku = "TEST-999",
            barcode = "9876543210123",
            name = "Updated Product",
            description = "Updated description",
            unitPrice = 250.00m,
            reorderlevel = 20,
            modifiedById = createdById
        };

        var response = await Client.PutAsJsonAsync($"{_baseUrl}9999", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithMissingName_ReturnsBadRequest()
    {
        var createdById = await SeedUserAsync();

        await SeedProductsAsync(createdById, 1);

        var request = new
        {
            id = 1,
            sku = "TEST-001",
            barcode = "1234567890123",
            name = "",
            description = "Updated description",
            unitPrice = 250.00m,
            reorderlevel = 20,
            modifiedById = createdById
        };

        var response = await Client.PutAsJsonAsync($"{_baseUrl}1", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
