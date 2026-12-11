using DotnetApiTemplate.Application.Common.Interfaces;
using DotnetApiTemplate.Domain.Entities;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotnetApiTemplate.ApiTests.Common;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected CustomWebApplicationFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    protected FakeCacheService Cache { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = new CustomWebApplicationFactory();

        Client = Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        Cache = Factory.Services.GetRequiredService<FakeCacheService>();

        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Database.EnsureCreatedAsync();
    }

    protected async Task<int> SeedUserAsync()
    {
        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var user = new User
        {
            Username = "testuser",
            Email = "testemail@email.com",
            PasswordHash = passwordHasher.HashPassword("TestPassword123!"),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        dbContext.User.Add(user);

        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    protected async Task SeedProductsAsync(int createdById, int count)
    {
        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        for (var i = 1; i <= count; i++)
        {
            dbContext.Product.Add(new Product
            {
                Sku = $"TEST-{i:D3}",
                BarCode = $"123456789{i:D4}",
                Name = $"Test Product {i}",
                Description = $"Integration test product {i}",
                UnitPrice = 100m + i,
                ReorderLevel = 10,
                CreatedById = createdById,
                IsActive = true
            });
        }

        await dbContext.SaveChangesAsync();
    }

    protected async Task SeedRegularRoleAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!await dbContext.Role.AnyAsync(r => r.Name == "Regular"))
        {
            dbContext.Role.Add(new Role
            {
                Name = "Regular"
            });

            await dbContext.SaveChangesAsync();
        }
    }

    protected async Task SeedRoleAsync(string roleName)
    {
        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!await dbContext.Role.AnyAsync(r => r.Name == roleName))
        {
            dbContext.Role.Add(new Role
            {
                Name = roleName
            });

            await dbContext.SaveChangesAsync();
        }
    }

    protected async Task ExecuteDbContextAsync(Func<AppDbContext, Task> action)
    {
        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await action(dbContext);
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();

        await Factory.DisposeAsync();
    }
}
