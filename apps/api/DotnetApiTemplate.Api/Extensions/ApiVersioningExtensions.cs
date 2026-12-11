using Asp.Versioning;

namespace DotnetApiTemplate.Api.Extensions;

public static class ApiVersioningExtensions
{
    public static IServiceCollection AddApiVersioningConfiguration(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        });

        return services;
    }

    public static IEndpointRouteBuilder MapApiV1(this WebApplication app)
    {
        var api = app.NewVersionedApi("DotnetApiTemplate");

        var v1 = api
            .MapGroup("/api/v{version:apiVersion}")
            .HasApiVersion(new ApiVersion(1, 0));

        return v1;
    }
}
