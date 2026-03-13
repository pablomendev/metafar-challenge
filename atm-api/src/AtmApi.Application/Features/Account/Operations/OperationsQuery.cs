using AtmApi.Application.Common;
using AtmApi.Domain.Common;

namespace AtmApi.Application.Features.Account.Operations;

public record OperationsQuery(
    string CardNumber,
    int Page,
    int PageSize,
    string? CardNumberFilter) : IQuery<OperationsResponse>
{
    public static Result<OperationsQuery> Create(string cardNumber, int page, int pageSize, string? cardNumberFilter)
    {
        if (page < 1)
            return Result<OperationsQuery>.Failure("Atm.InvalidPage", "El número de página debe ser mayor o igual a 1.");

        if (pageSize < 1)
            return Result<OperationsQuery>.Failure("Atm.InvalidPageSize", "El tamaño de página debe ser mayor o igual a 1.");

        return Result<OperationsQuery>.Success(new OperationsQuery(cardNumber, page, pageSize, cardNumberFilter));
    }
}
