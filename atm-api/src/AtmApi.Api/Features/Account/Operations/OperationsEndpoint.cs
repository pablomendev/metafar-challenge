using AtmApi.Api.Common;
using AtmApi.Application.Features.Account.Operations;
using MediatR;

namespace AtmApi.Api.Features.Account.Operations;

public static class OperationsEndpoint
{
    public static void MapOperationsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/account/operations", async (
            HttpContext ctx,
            ISender sender,
            int page = 1,
            int pageSize = 10,
            string? cardNumber = null) =>
        {
            var authenticatedCard = ctx.User.FindFirst("cardNumber")?.Value ?? string.Empty;
            pageSize = Math.Min(pageSize, 100);

            var query = OperationsQuery.Create(authenticatedCard, page, pageSize, cardNumber);

            if (!query.IsSuccess)
                return Results.BadRequest(new ErrorResponse(query.ErrorCode!, query.ErrorMessage!));

            var result = await sender.Send(query.Value);

            if (!result.IsSuccess)
                return Results.NotFound(new ErrorResponse(result.ErrorCode!, result.ErrorMessage!));

            return Results.Ok(result.Value);
        })
        .WithName("Operations")
        .WithTags("Account")
        .RequireAuthorization()
        .Produces<OperationsResponse>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ErrorResponse>(StatusCodes.Status404NotFound)
        .WithOpenApi();
    }
}
