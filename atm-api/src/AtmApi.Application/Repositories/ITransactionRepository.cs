using AtmApi.Domain.Entities;

namespace AtmApi.Application.Repositories;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<(IReadOnlyList<Transaction> Items, int TotalCount)> GetPagedByCardNumberAsync(
        string cardNumber,
        int page,
        int pageSize,
        string? cardNumberFilter = null,
        CancellationToken ct = default);
}
