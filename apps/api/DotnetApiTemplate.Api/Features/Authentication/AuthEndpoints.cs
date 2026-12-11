using DotnetApiTemplate.Api.Common.Responses;
using DotnetApiTemplate.Application.Features.Authentication.Commands.Login;
using DotnetApiTemplate.Application.Features.Authentication.Commands.Register;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DotnetApiTemplate.Api.Features.Authentication;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Authentication").AllowAnonymous();

        group.MapPost("/login", LoginAsync).RequireRateLimiting("LoginPolicy");
        group.MapPost("/register", RegisterAsync);

        // NOTES:
        //  .RequireRateLimiting("LoginPolicy") - applies the rate limiting policy defined in Program.cs to the login endpoint

        return app;
    }

    private static async Task<IResult> LoginAsync([FromBody] LoginCommand command, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        var response = ResponseResult<LoginResult>.Ok(result, "User logged in successfully.");

        return Results.Ok(response);
    }

    private static async Task<IResult> RegisterAsync(RegisterCommand command, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        var response = ResponseResult<RegisterResult>.Ok(result, "User registered successfully.");

        return Results.Ok(response);
    }
}
