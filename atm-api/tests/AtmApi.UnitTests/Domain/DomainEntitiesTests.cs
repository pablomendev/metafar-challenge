using AtmApi.Domain.Entities;
using AtmApi.Domain.Enums;
using AtmApi.Domain.ValueObjects;
using FluentAssertions;

namespace AtmApi.UnitTests.Domain;

[Trait("Category", "Unit")]
public class DomainEntitiesTests
{
    [Fact]
    public void User_Properties_SetAndGet()
    {
        var user = new User
        {
            Id = 1,
            Name = "Pablo Mendez",
            Accounts = []
        };

        user.Id.Should().Be(1);
        user.Name.Should().Be("Pablo Mendez");
        user.Accounts.Should().BeEmpty();
    }

    [Fact]
    public void Account_Properties_SetAndGet()
    {
        var user = new User { Id = 1, Name = "Pablo" };
        var card = new Card { Id = 1 };
        var tx = new Transaction { Id = 1 };
        var account = new Account
        {
            Id = 2,
            AccountNumber = 1000000001L,
            Balance = Money.From(5000m),
            LastWithdrawalDate = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc),
            RowVersion = [1, 2, 3],
            UserId = 1,
            User = user,
            Cards = [card],
            Transactions = [tx]
        };

        account.Id.Should().Be(2);
        account.AccountNumber.Should().Be(1000000001L);
        account.Balance.Should().Be(Money.From(5000m));
        account.LastWithdrawalDate.Should().NotBeNull();
        account.RowVersion.Should().HaveCount(3);
        account.UserId.Should().Be(1);
        account.User.Should().Be(user);
        account.Cards.Should().HaveCount(1);
        account.Transactions.Should().HaveCount(1);
    }

    [Fact]
    public void Card_Properties_SetAndGet()
    {
        var account = new Account { Id = 1 };
        var card = new Card
        {
            Id = 5,
            CardNumber = "4111111111111111",
            PinHash = "hashed",
            IsBlocked = true,
            FailedAttempts = 3,
            AccountId = 1,
            Account = account
        };

        card.Id.Should().Be(5);
        card.CardNumber.Should().Be("4111111111111111");
        card.PinHash.Should().Be("hashed");
        card.IsBlocked.Should().BeTrue();
        card.FailedAttempts.Should().Be(3);
        card.AccountId.Should().Be(1);
        card.Account.Should().Be(account);
    }

    [Fact]
    public void Transaction_Properties_SetAndGet()
    {
        var account = new Account { Id = 1 };
        var card = new Card { Id = 2 };
        var timestamp = DateTime.UtcNow;
        var tx = new Transaction
        {
            Id = 10,
            Amount = Money.From(200m),
            Type = TransactionType.Withdrawal,
            Timestamp = timestamp,
            AccountId = 1,
            Account = account,
            CardId = 2,
            Card = card
        };

        tx.Id.Should().Be(10);
        tx.Amount.Should().Be(Money.From(200m));
        tx.Type.Should().Be(TransactionType.Withdrawal);
        tx.Timestamp.Should().Be(timestamp);
        tx.AccountId.Should().Be(1);
        tx.Account.Should().Be(account);
        tx.CardId.Should().Be(2);
        tx.Card.Should().Be(card);
    }
}
