using System.Data;
using AtmApi.Application.Features.Account.Withdraw;
using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Domain.Entities;
using AtmApi.Domain.Enums;
using AtmApi.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace AtmApi.UnitTests.Features.Account;

[Trait("Category", "Unit")]
public class WithdrawHandlerTests
{
    private readonly IAccountRepository _accountRepo = Substitute.For<IAccountRepository>();
    private readonly ICardRepository _cardRepo = Substitute.For<ICardRepository>();
    private readonly ITransactionRepository _txRepo = Substitute.For<ITransactionRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    public WithdrawHandlerTests()
    {
        _uow.BeginTransactionAsync(Arg.Any<IsolationLevel>(), Arg.Any<CancellationToken>())
            .Returns(Substitute.For<ITransactionScope>());
    }

    private (AtmApi.Domain.Entities.Account account, Card card) Setup(decimal balance = 1000m)
    {
        var account = new AtmApi.Domain.Entities.Account
        {
            Id = 1,
            AccountNumber = 1000000001L,
            Balance = Money.From(balance),
            Cards = []
        };
        var card = new Card { Id = 1, CardNumber = "4111111111111111", AccountId = 1 };
        account.Cards.Add(card);

        _cardRepo.GetByCardNumberAsync("4111111111111111", default).Returns(card);
        _accountRepo.GetByIdAsync(1, default).Returns(account);
        return (account, card);
    }

    private WithdrawHandler CreateHandler() =>
        new(_accountRepo, _cardRepo, _txRepo, _uow, _cache);

    [Fact]
    public async Task Handle_ValidAmount_DeductsBalance_CreatesTransaction()
    {
        var (account, card) = Setup(1000m);
        Transaction? captured = null;
        _txRepo.When(r => r.Add(Arg.Any<Transaction>())).Do(ci => captured = ci.Arg<Transaction>());

        var result = await CreateHandler().Handle(
            new WithdrawCommand("4111111111111111", 200m), default);

        result.IsSuccess.Should().BeTrue();
        account.Balance.Should().Be(Money.From(800m));
        account.LastWithdrawalDate.Should().NotBeNull();
        captured.Should().NotBeNull();
        captured!.Amount.Should().Be(Money.From(200m));
        captured.Type.Should().Be(TransactionType.Withdrawal);
        captured.CardId.Should().Be(card.Id);
    }

    [Fact]
    public async Task Handle_InsufficientFunds_ReturnsFailure()
    {
        Setup(100m);

        var result = await CreateHandler().Handle(
            new WithdrawCommand("4111111111111111", 500m), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.InsufficientFunds");
    }

    [Fact]
    public async Task Handle_CardNotFound_ReturnsFailure()
    {
        _cardRepo.GetByCardNumberAsync("0000000000000000", default)
            .Returns((Card?)null);

        var result = await CreateHandler().Handle(
            new WithdrawCommand("0000000000000000", 100m), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.CardNotFound");
    }

    [Fact]
    public async Task Handle_Success_InvalidatesCache()
    {
        Setup(1000m);

        await CreateHandler().Handle(new WithdrawCommand("4111111111111111", 100m), default);

        await _cache.Received(1).RemoveByPrefixAsync(Arg.Is<string>(s => s.Contains("operations:")));
    }

    [Fact]
    public async Task Handle_ConcurrencyConflict_PropagatesException()
    {
        Setup(1000m);
        _uow.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns<int>(_ => throw new DbUpdateConcurrencyException());

        var act = () => CreateHandler().Handle(new WithdrawCommand("4111111111111111", 100m), default);

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task Handle_Success_CommitsTransaction()
    {
        Setup(1000m);
        var mockTx = Substitute.For<ITransactionScope>();
        _uow.BeginTransactionAsync(Arg.Any<IsolationLevel>(), Arg.Any<CancellationToken>())
            .Returns(mockTx);

        await CreateHandler().Handle(new WithdrawCommand("4111111111111111", 100m), default);

        await mockTx.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UsesSerializableIsolation()
    {
        Setup(1000m);

        await CreateHandler().Handle(new WithdrawCommand("4111111111111111", 100m), default);

        await _uow.Received(1).BeginTransactionAsync(
            IsolationLevel.Serializable, Arg.Any<CancellationToken>());
    }
}
