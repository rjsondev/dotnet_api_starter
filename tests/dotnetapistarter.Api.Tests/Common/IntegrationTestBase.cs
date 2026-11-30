using DotnetApiStarter.Domain.Entities;
using DotnetApiStarter.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace dotnetapistarter.Api.Tests.Common;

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

        var user = new User
        {
            Username = "testuser",
            Email = "testemail@email.com",
            PasswordHash = "$2a$11$oNOta68Ityz6OeBIZe5Mves7POugPs5PLq36YE1/TBv1cTbCPEWoG",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        dbContext.User.Add(user);

        await dbContext.SaveChangesAsync();

        return user.Id;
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
