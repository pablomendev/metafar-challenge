using AtmApi.Application.Repositories;
using AtmApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AtmApi.Infrastructure.Persistence.Repositories;

public class TransactionRepository(AtmDbContext context) : ITransactionRepository
{
    public void Add(Transaction transaction) => context.Transactions.Add(transaction);

    public async Task<(IReadOnlyList<Transaction> Items, int TotalCount)> GetPagedByCardNumberAsync(
        string cardNumber, int page, int pageSize, string? cardNumberFilter, CancellationToken ct)
    {
        var query = context.Transactions
            .AsNoTracking()
            .Where(t => t.Account.Cards.Any(c => c.CardNumber == cardNumber));

        if (!string.IsNullOrEmpty(cardNumberFilter))
            query = query.Where(t => t.Card != null && t.Card.CardNumber == cardNumberFilter);

        query = query.OrderByDescending(t => t.Timestamp);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }
}
