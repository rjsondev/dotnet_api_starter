using MediatR;

namespace DotnetApiBackend.Application.Features.Products.Queries.GetProducts;

public sealed record GetProductsQuery : IRequest<GetProductsResult>;
