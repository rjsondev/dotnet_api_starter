using DotnetApiTemplate.Api.Common.Responses;
using DotnetApiTemplate.Application.Features.Products.Commands.CreateProduct;
using DotnetApiTemplate.Application.Features.Products.Commands.DeleteProduct;
using DotnetApiTemplate.Application.Features.Products.Commands.SetProductStatus;
using DotnetApiTemplate.Application.Features.Products.Commands.UpdateProduct;
using DotnetApiTemplate.Application.Features.Products.Queries.GetProducts;
using DotnetApiTemplate.Application.Features.Products.Queries.GetProductsPaged;
using MediatR;

namespace DotnetApiTemplate.Api.Features.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/product").WithTags("Products");

        group.MapPost("/", CreateProduct);
        group.MapGet("/paged", GetProductsPaged);
        group.MapGet("/", GetProducts);
        group.MapPut("/{id:int}", UpdateProduct);
        group.MapPatch("/{id:int}/status", SetProductStatus);
        group.MapDelete("/{id:int}", DeleteProduct);

        // for multiple roles
        group.MapGet("/auth", GetProductsAuthenticated).RequireAuthorization("RegularSales");

        // NOTES:
        //  .WithTags("Products") - used for Swagger documentation grouping
        //  .WithOpenApi() - used to generate OpenAPI documentation for the endpoint
        // group.MapGet("/auth", GetProductsAuthenticated).RequireAuthorization("AdminOnly");    - Only 1 role
        // group.MapGet("/auth", GetProductsAuthenticated).RequireAuthorization("AuthenticatedUser");    - Any authenticated user

        return app;
    }

    private static async Task<IResult> CreateProduct(CreateProductCommand command, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        var response = ResponseResult<CreateProductResult>.Ok(result, "Product created successfully.");

        return Results.Created(string.Empty, response);
    }
    
    private static async Task<IResult> GetProducts(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductsQuery(), cancellationToken);
        var response = ResponseResult<GetProductsResult>.Ok(result, "Products retrieved successfully.");

        return Results.Ok(response);
    }

    private static async Task<IResult> GetProductsAuthenticated(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductsQuery(), cancellationToken);
        var response = ResponseResult<GetProductsResult>.Ok(result, "Products retrieved successfully.");

        return Results.Ok(response);
    }

    private static async Task<IResult> GetProductsPaged(
        int? pageNumber,
        int? pageSize,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetProductsPagedQuery(pageNumber ?? 1, Math.Min(pageSize ?? 20, 100)),
            cancellationToken);

        return Results.Ok(ResponseResult<GetProductsPagedResult>.Ok(result, "Products retrieved successfully."));
    }

    private static async Task<IResult> UpdateProduct(int id, UpdateProductCommand command, ISender sender, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return Results.BadRequest();
        }

        //await sender.Send(command, cancellationToken);
        //return Results.NoContent();

        var result = await sender.Send(command, cancellationToken);
        var response = ResponseResult<UpdateProductResult>.Ok(result, "Product updated successfully.");

        return Results.Ok(response);
    }

    private static async Task<IResult> SetProductStatus(int id, SetProductStatusCommand command, ISender sender, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return Results.BadRequest();
        }

        //await sender.Send(command, cancellationToken);
        //return Results.NoContent();

        var result = await sender.Send(command, cancellationToken);
        var response = ResponseResult<SetProductStatusResult>.Ok(result, "Product status updated successfully.");

        return Results.Ok(response);
    }

    private static async Task<IResult> DeleteProduct(int id, ISender sender, CancellationToken cancellationToken)
    {
        var command = new DeleteProductCommand(id);

        //await sender.Send(command, cancellationToken);
        //return Results.NoContent();

        var result = await sender.Send(command, cancellationToken);
        var response = ResponseResult<DeleteProductResult>.Ok(result, "Product deleted successfully.");

        return Results.Ok(response);
    }
}
