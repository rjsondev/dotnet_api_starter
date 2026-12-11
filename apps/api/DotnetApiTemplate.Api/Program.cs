using DotnetApiTemplate.Api.Extensions;
using DotnetApiTemplate.Api.Features.Authentication;
using DotnetApiTemplate.Api.Features.Products;
using DotnetApiTemplate.Api.Middleware;
using DotnetApiTemplate.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add services to the container.
    // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
    builder.Services.AddOpenApi();

    // # Serilog becomes the provider behind ILogger<T>.
    builder.Services.AddSerilog((services, loggerConfiguration) =>
        loggerConfiguration
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext());

    // # Dependency Injection for Infrastructure Layer
    builder.Services.AddInfrastructure(builder.Configuration);

    // # Register commands and queries with MediatR
    builder.Services.AddApplication();

    // # Register API versioning
    builder.Services.AddApiVersioningConfiguration();

    // # Register the global exception handler and problem details middleware
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    // # Register JWT authentication and authorization
    builder.Services.AddJwtAuthentication(builder.Configuration);

    // # Register rate limiting policies
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.AddFixedWindowLimiter("LoginPolicy", limiter =>
        {
            limiter.PermitLimit = 5;
            limiter.Window = TimeSpan.FromMinutes(1);
            limiter.QueueLimit = 0;
            limiter.AutoReplenishment = true;
        });
    });

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    app.UseHttpsRedirection();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    var v1 = app.MapApiV1();
    v1.MapProductEndpoints();
    v1.MapAuthEndpoints();

    app.Run();
}
catch (Exception ex)
when (!ex.GetType().Name.Equals("HostAbortedException", StringComparison.Ordinal))
{
    Log.Fatal(ex, "Unhandled exception"); throw;
}
finally
{
    Log.Information("Shutting down DotnetApiTemplate API");
    Log.CloseAndFlush();
}

// # This exposes the generated Program class so WebApplicationFactory can initialize your actual API application.
public partial class Program { }