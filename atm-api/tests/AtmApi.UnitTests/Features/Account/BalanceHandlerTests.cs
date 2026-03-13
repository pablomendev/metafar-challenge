using AtmApi.Application.Features.Account.Balance;
using AtmApi.Application.Repositories;
using AtmApi.Domain.Entities;
using AtmApi.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;

namespace AtmApi.UnitTests.Features.Account;

[Trait("Category", "Unit")]
public class BalanceHandlerTests
{
    private readonly IAccountRepository _accountRepo = Substitute.For<IAccountRepository>();

    [Fact]
    public async Task Handle_ValidCard_ReturnsBalanceInfo()
    {
        var account = new AtmApi.Domain.Entities.Account
        {
            Id = 1,
            AccountNumber = 1000000001L,
            Balance = Money.From(5000m),
            LastWithdrawalDate = new DateTime(2026, 2, 10, 14, 30, 0, DateTimeKind.Utc),
            User = new User { Name = "Pablo Mendez" }
        };
        _accountRepo.GetByCardNumberAsync("4111111111111111", default).Returns(account);

        var handler = new BalanceHandler(_accountRepo);
        var result = await handler.Handle(new BalanceQuery("4111111111111111"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.UserName.Should().Be("Pablo Mendez");
        result.Value.AccountNumber.Should().Be(1000000001L);
        result.Value.Balance.Should().Be(5000m);
    }

    [Fact]
    public async Task Handle_CardNotFound_ReturnsFailure()
    {
        _accountRepo.GetByCardNumberAsync("0000000000000000", default)
            .Returns((AtmApi.Domain.Entities.Account?)null);

        var handler = new BalanceHandler(_accountRepo);
        var result = await handler.Handle(new BalanceQuery("0000000000000000"), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.CardNotFound");
    }
}
