using DotnetApiTemplate.Application.Common.Interfaces;
using DotnetApiTemplate.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StackExchange.Redis;

namespace DotnetApiTemplate.ApiTests.Common;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public CustomWebApplicationFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // # Override JWT configuration for integration tests.
        builder.UseSetting("Jwt:Key", "JpZG/2Off8SvZ0o3yhBX1W5aAO4wKLVZPrYHlPdb6PwROORosXg+Ud6wt2TAVeztPZOiW7fEXkBXaeZQ5zCIAw==");
        builder.UseSetting("Jwt:Issuer", "DotnetApiTemplate.Api");
        builder.UseSetting("Jwt:Audience", "DotnetApiTemplate.Web");
        builder.UseSetting("Jwt:ExpirationMinutes", "30");

        builder.ConfigureTestServices(services =>
        {
            // # Remove the existing SQL Server registrations. 
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<IApplicationDbContext>();

            // # Remove the existing cache service registration.
            services.RemoveAll<ICacheService>();
            services.RemoveAll<IConnectionMultiplexer>();
            services.RemoveAll<IDistributedCache>();

            // # Register SQLite for integration testing.
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            // # Register the application database abstraction.
            services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<AppDbContext>());

            // # Register the fake cache service for integration testing.
            services.AddSingleton<FakeCacheService>();
            services.AddSingleton<ICacheService>(provider => provider.GetRequiredService<FakeCacheService>());
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();
        }

        base.Dispose(disposing);
    }
}
