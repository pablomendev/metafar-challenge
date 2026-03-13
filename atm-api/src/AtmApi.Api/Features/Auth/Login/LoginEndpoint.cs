using AtmApi.Api.Common;
using AtmApi.Application.Features.Auth.Login;
using MediatR;

namespace AtmApi.Api.Features.Auth.Login;

public static class LoginEndpoint
{
    public static void MapLoginEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", async (LoginRequest request, ISender sender) =>
        {
            var command = LoginCommand.Create(request.CardNumber, request.Pin);

            if (!command.IsSuccess)
                return Results.BadRequest(new ErrorResponse(command.ErrorCode!, command.ErrorMessage!));

            var result = await sender.Send(command.Value);

            if (!result.IsSuccess)
            {
                return result.ErrorCode switch
                {
                    "Atm.CardNotFound" => Results.NotFound(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!)),
                    "Atm.CardBlocked" => Results.Json(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!), statusCode: 403),
                    _ => Results.Json(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!), statusCode: 401)
                };
            }

            return Results.Ok(result.Value);
        })
        .WithName("Login")
        .WithTags("Auth")
        .AllowAnonymous()
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
        .WithOpenApi();
    }
}
