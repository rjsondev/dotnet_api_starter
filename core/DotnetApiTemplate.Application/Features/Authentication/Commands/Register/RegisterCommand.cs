using MediatR;

namespace DotnetApiTemplate.Application.Features.Authentication.Commands.Register;

public sealed record RegisterCommand(string Username, string Email, string Password) 
    : IRequest<RegisterResult>;
