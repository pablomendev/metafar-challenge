using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Domain.Common;
using MediatR;

namespace AtmApi.Application.Features.Account.Operations;

public class OperationsHandler(
    ITransactionRepository transactionRepo,
    IAccountRepository accountRepo,
    ICacheService cache) : IRequestHandler<OperationsQuery, Result<OperationsResponse>>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    public async Task<Result<OperationsResponse>> Handle(OperationsQuery request, CancellationToken ct)
    {
        var account = await accountRepo.GetByCardNumberAsync(request.CardNumber, ct);
        if (account is null)
            return Result<OperationsResponse>.Failure("Atm.CardNotFound", "Tarjeta no encontrada.");

        var cacheKey = $"operations:{account.Id}:{request.Page}:{request.PageSize}:{request.CardNumberFilter ?? "all"}";
        var cached = await cache.GetAsync<OperationsResponse>(cacheKey);
        if (cached is not null)
            return Result<OperationsResponse>.Success(cached);

        var (items, total) = await transactionRepo.GetPagedByCardNumberAsync(
            request.CardNumber, request.Page, request.PageSize, request.CardNumberFilter, ct);

        var response = new OperationsResponse(
            items.Select(t => new OperationItem(t.Amount.Amount, t.Type.ToString(), t.Timestamp)).ToList(),
            request.Page,
            request.PageSize,
            total,
            (request.Page * request.PageSize) < total);

        await cache.SetAsync(cacheKey, response, CacheTtl);
        return Result<OperationsResponse>.Success(response);
    }
}
