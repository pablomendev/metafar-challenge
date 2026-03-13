using AtmApi.Domain.Common;
using AtmApi.Domain.ValueObjects;

namespace AtmApi.Domain.Entities;

public class Account
{
    public int Id { get; set; }
    public long AccountNumber { get; set; }
    public Money Balance { get; set; }
    public DateTime? LastWithdrawalDate { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public ICollection<Card> Cards { get; set; } = [];
    public ICollection<Transaction> Transactions { get; set; } = [];

    public Result<Money> Withdraw(Money amount)
    {
        if (amount > Balance)
            return Result<Money>.Failure("Atm.InsufficientFunds", "Saldo insuficiente.");

        Balance -= amount;
        LastWithdrawalDate = DateTime.UtcNow;

        return Result<Money>.Success(Balance);
    }
}
