using AtmApi.Domain.Entities;

namespace AtmApi.Application.Repositories;

public interface ICardRepository
{
    Task<Card?> GetByCardNumberAsync(string cardNumber, CancellationToken ct = default);
    void Update(Card card);
}
