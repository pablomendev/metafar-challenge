using AtmApi.Api.Common;
using AtmApi.Application.Features.Account.Withdraw;
using MediatR;

namespace AtmApi.Api.Features.Account.Withdraw;

public static class WithdrawEndpoint
{
    public static void MapWithdrawEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/account/withdraw", async (WithdrawRequest request, HttpContext ctx, ISender sender) =>
        {
            var cardNumber = ctx.User.FindFirst("cardNumber")?.Value ?? string.Empty;
            var command = WithdrawCommand.Create(cardNumber, request.Amount);

            if (!command.IsSuccess)
                return Results.BadRequest(new ErrorResponse(command.ErrorCode!, command.ErrorMessage!));

            var result = await sender.Send(command.Value);

            if (!result.IsSuccess)
            {
                return result.ErrorCode switch
                {
                    "Atm.CardNotFound" or "Atm.AccountNotFound" => Results.NotFound(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!)),
                    _ => Results.BadRequest(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!))
                };
            }

            return Results.Ok(result.Value);
        })
        .WithName("Withdraw")
        .WithTags("Account")
        .RequireAuthorization()
        .Produces<WithdrawResponse>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
        .Produces<ErrorResponse>(StatusCodes.Status409Conflict)
        .WithOpenApi();
    }
}
