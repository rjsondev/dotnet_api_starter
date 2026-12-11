using MediatR;

namespace DotnetApiBackend.Application.Features.Products.Commands.DeleteProduct;

public sealed record DeleteProductCommand(
    int Id
) : IRequest<DeleteProductResult>;
