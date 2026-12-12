using DotnetApiTemplate.ApiTests.Common;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace DotnetApiTemplate.ApiTests.Features.Products;

public class SetProductStatusTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/product/";

    [Fact]
    public async Task SetProductStatus_WithValidRequest_ReturnsOkAndUpdatesStatus()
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
            isActive = false,
            modifiedById = createdById
        };

        // Act
        var response = await Client.PatchAsJsonAsync($"{_baseUrl}{productId}/status", request);

        // Assert HTTP response
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Assert database persistence
        await ExecuteDbContextAsync(async dbContext =>
        {
            var updatedProduct = await dbContext.Product
                .AsNoTracking()
                .FirstAsync(x => x.Id == productId);

            Assert.False(updatedProduct.IsActive);
        });
    }

    [Fact]
    public async Task SetProductStatus_WithNonExistingId_ReturnsNotFound()
    {
        var createdById = await SeedUserAsync();

        var request = new
        {
            id = 9999,
            isActive = false,
            modifiedById = createdById
        };

        var response = await Client.PatchAsJsonAsync($"{_baseUrl}9999/status", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetProductStatus_WithMismatchedId_ReturnsBadRequest()
    {
        var createdById = await SeedUserAsync();

        await SeedProductsAsync(createdById, 1);

        var request = new
        {
            id = 9999,
            isActive = false,
            modifiedById = createdById
        };

        var response = await Client.PatchAsJsonAsync($"{_baseUrl}1/status", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
