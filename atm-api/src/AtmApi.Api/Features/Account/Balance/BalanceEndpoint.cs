using AtmApi.Api.Common;
using AtmApi.Application.Features.Account.Balance;
using MediatR;

namespace AtmApi.Api.Features.Account.Balance;

public static class BalanceEndpoint
{
    public static void MapBalanceEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/account/balance", async (HttpContext ctx, ISender sender) =>
        {
            var cardNumber = ctx.User.FindFirst("cardNumber")?.Value ?? string.Empty;
            var result = await sender.Send(new BalanceQuery(cardNumber));

            if (!result.IsSuccess)
                return Results.NotFound(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!));

            return Results.Ok(result.Value);
        })
        .WithName("Balance")
        .WithTags("Account")
        .RequireAuthorization()
        .Produces<BalanceResponse>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
        .WithOpenApi();
    }
}
