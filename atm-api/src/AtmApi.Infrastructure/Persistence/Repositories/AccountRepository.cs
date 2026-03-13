using AtmApi.Application.Repositories;
using AtmApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AtmApi.Infrastructure.Persistence.Repositories;

public class AccountRepository(AtmDbContext context) : IAccountRepository
{
    public Task<Account?> GetByCardNumberAsync(string cardNumber, CancellationToken ct) =>
        context.Accounts
               .Include(a => a.User)
               .Include(a => a.Cards)
               .FirstOrDefaultAsync(a => a.Cards.Any(c => c.CardNumber == cardNumber), ct);

    public Task<Account?> GetByIdAsync(int accountId, CancellationToken ct) =>
        context.Accounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);

    public void Update(Account account) => context.Accounts.Update(account);
}
