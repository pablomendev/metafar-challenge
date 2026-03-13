using AtmApi.Application.Features.Account.Operations;
using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Domain.Entities;
using AtmApi.Domain.Enums;
using AtmApi.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;

namespace AtmApi.UnitTests.Features.Account;

[Trait("Category", "Unit")]
public class OperationsHandlerTests
{
    private readonly ITransactionRepository _txRepo = Substitute.For<ITransactionRepository>();
    private readonly IAccountRepository _accountRepo = Substitute.For<IAccountRepository>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    private List<Transaction> BuildTransactions(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new Transaction
            {
                Id = i,
                Amount = Money.From(i * 100m),
                Type = TransactionType.Withdrawal,
                Timestamp = DateTime.UtcNow.AddMinutes(-i)
            })
            .ToList();

    [Fact]
    public async Task Handle_ValidCard_ReturnsPaginatedOperations()
    {
        var account = new AtmApi.Domain.Entities.Account { Id = 1, AccountNumber = 1000000001L };
        _accountRepo.GetByCardNumberAsync("4111111111111111", default).Returns(account);
        var transactions = BuildTransactions(15);
        _txRepo.GetPagedByCardNumberAsync("4111111111111111", 1, 10, null, default)
               .Returns((transactions.Take(10).ToList() as IReadOnlyList<Transaction>, 15));
        _cache.GetAsync<OperationsResponse>(Arg.Any<string>()).Returns((OperationsResponse?)null);

        var handler = new OperationsHandler(_txRepo, _accountRepo, _cache);
        var result = await handler.Handle(
            new OperationsQuery("4111111111111111", 1, 10, null), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Data.Should().HaveCount(10);
        result.Value.TotalCount.Should().Be(15);
        result.Value.HasNext.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_CardNotFound_ReturnsFailure()
    {
        _accountRepo.GetByCardNumberAsync("0000000000000000", default)
            .Returns((AtmApi.Domain.Entities.Account?)null);

        var handler = new OperationsHandler(_txRepo, _accountRepo, _cache);
        var result = await handler.Handle(
            new OperationsQuery("0000000000000000", 1, 10, null), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.CardNotFound");
    }

    [Fact]
    public async Task Handle_CacheHit_ReturnsCachedResponse_WithoutCallingRepo()
    {
        var account = new AtmApi.Domain.Entities.Account { Id = 1, AccountNumber = 1000000001L };
        _accountRepo.GetByCardNumberAsync("4111111111111111", default).Returns(account);
        var cached = new OperationsResponse([], 1, 10, 0, false);
        _cache.GetAsync<OperationsResponse>(Arg.Any<string>()).Returns(cached);

        var handler = new OperationsHandler(_txRepo, _accountRepo, _cache);
        var result = await handler.Handle(new OperationsQuery("4111111111111111", 1, 10, null), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(cached);
        await _txRepo.DidNotReceive().GetPagedByCardNumberAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CacheMiss_SetsResultInCache()
    {
        var account = new AtmApi.Domain.Entities.Account { Id = 1, AccountNumber = 1000000001L };
        _accountRepo.GetByCardNumberAsync("4111111111111111", default).Returns(account);
        _cache.GetAsync<OperationsResponse>(Arg.Any<string>()).Returns((OperationsResponse?)null);
        var txs = BuildTransactions(5);
        _txRepo.GetPagedByCardNumberAsync("4111111111111111", 1, 10, null, default)
               .Returns((txs as IReadOnlyList<Transaction>, 5));

        var handler = new OperationsHandler(_txRepo, _accountRepo, _cache);
        await handler.Handle(new OperationsQuery("4111111111111111", 1, 10, null), default);

        await _cache.Received(1).SetAsync(
            Arg.Any<string>(), Arg.Any<OperationsResponse>(), Arg.Any<TimeSpan>());
    }

    [Fact]
    public async Task Handle_WithCardFilter_PassesFilterToRepository()
    {
        var account = new AtmApi.Domain.Entities.Account { Id = 1, AccountNumber = 1000000001L };
        _accountRepo.GetByCardNumberAsync("4111111111111111", default).Returns(account);
        _cache.GetAsync<OperationsResponse>(Arg.Any<string>()).Returns((OperationsResponse?)null);
        _txRepo.GetPagedByCardNumberAsync("4111111111111111", 1, 10, "4111111111111111", default)
               .Returns((new List<Transaction>() as IReadOnlyList<Transaction>, 0));

        var handler = new OperationsHandler(_txRepo, _accountRepo, _cache);
        var result = await handler.Handle(
            new OperationsQuery("4111111111111111", 1, 10, "4111111111111111"), default);

        result.IsSuccess.Should().BeTrue();
        await _txRepo.Received(1).GetPagedByCardNumberAsync(
            "4111111111111111", 1, 10, "4111111111111111", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_LastPage_HasNextFalse()
    {
        var account = new AtmApi.Domain.Entities.Account { Id = 1, AccountNumber = 1000000001L };
        _accountRepo.GetByCardNumberAsync("4111111111111111", default).Returns(account);
        _cache.GetAsync<OperationsResponse>(Arg.Any<string>()).Returns((OperationsResponse?)null);
        var txs = BuildTransactions(5);
        _txRepo.GetPagedByCardNumberAsync("4111111111111111", 1, 10, null, default)
               .Returns((txs as IReadOnlyList<Transaction>, 5));

        var handler = new OperationsHandler(_txRepo, _accountRepo, _cache);
        var result = await handler.Handle(new OperationsQuery("4111111111111111", 1, 10, null), default);

        result.Value.HasNext.Should().BeFalse();
    }
}
