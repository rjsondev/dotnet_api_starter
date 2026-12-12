using DotnetApiTemplate.ApiTests.Common;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace DotnetApiTemplate.ApiTests.Features.Products;

public class DeleteProductTests : IntegrationTestBase
{
    private string _baseUrl = "/api/v1/product/";

    [Fact]
    public async Task DeleteProduct_WithExistingId_ReturnsOkAndDeletesProduct()
    {
        var createdById = await SeedUserAsync();
        await SeedProductsAsync(createdById, 1);

        int productId;

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var product = await dbContext.Product.FirstAsync(x => x.Sku == "TEST-001");
            productId = product.Id;
        }

        var response = await Client.DeleteAsync($"{_baseUrl}{productId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var product = await dbContext.Product.FirstOrDefaultAsync(x => x.Id == productId);

            Assert.Null(product);
        });
    }

    [Fact]
    public async Task DeleteProduct_WithNonExistingId_ReturnsNotFound()
    {
        var response = await Client.DeleteAsync($"{_baseUrl}99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
