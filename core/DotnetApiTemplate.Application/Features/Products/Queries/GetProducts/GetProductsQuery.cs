using MediatR;

namespace DotnetApiTemplate.Application.Features.Products.Queries.GetProducts;

public sealed record GetProductsQuery : IRequest<GetProductsResult>;
