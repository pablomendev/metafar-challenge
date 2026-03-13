using AtmApi.Application.Repositories;
using AtmApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AtmApi.Infrastructure.Persistence.Repositories;

public class CardRepository(AtmDbContext context) : ICardRepository
{
    public Task<Card?> GetByCardNumberAsync(string cardNumber, CancellationToken ct) =>
        context.Cards
               .Include(c => c.Account).ThenInclude(a => a.User)
               .FirstOrDefaultAsync(c => c.CardNumber == cardNumber, ct);

    public void Update(Card card) => context.Cards.Update(card);
}
