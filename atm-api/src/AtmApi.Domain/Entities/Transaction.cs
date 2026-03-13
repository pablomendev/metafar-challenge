using AtmApi.Domain.Enums;
using AtmApi.Domain.ValueObjects;

namespace AtmApi.Domain.Entities;

public class Transaction
{
    public int Id { get; set; }
    public Money Amount { get; set; }
    public TransactionType Type { get; set; }
    public DateTime Timestamp { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public int? CardId { get; set; }
    public Card? Card { get; set; }
}
