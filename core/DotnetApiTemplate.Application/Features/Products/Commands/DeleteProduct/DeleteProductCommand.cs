using MediatR;

namespace DotnetApiTemplate.Application.Features.Products.Commands.DeleteProduct;

public sealed record DeleteProductCommand(
    int Id
) : IRequest<DeleteProductResult>;
