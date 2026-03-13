using AtmApi.Domain.Entities;

namespace AtmApi.Application.Repositories;

public interface IAccountRepository
{
    Task<Account?> GetByCardNumberAsync(string cardNumber, CancellationToken ct = default);
    Task<Account?> GetByIdAsync(int accountId, CancellationToken ct = default);
    void Update(Account account);
}
