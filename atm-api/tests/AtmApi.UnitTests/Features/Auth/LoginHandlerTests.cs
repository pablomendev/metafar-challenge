using AtmApi.Application.Features.Auth.Login;
using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace AtmApi.UnitTests.Features.Auth;

[Trait("Category", "Unit")]
public class LoginHandlerTests
{
    private readonly ICardRepository _cardRepo = Substitute.For<ICardRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IJwtService _jwt = Substitute.For<IJwtService>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();

    private Card ActiveCard() => new()
    {
        Id = 1,
        CardNumber = "4111111111111111",
        PinHash = "hashed-1234",
        IsBlocked = false,
        FailedAttempts = 0
    };

    private LoginHandler CreateHandler() => new(_cardRepo, _uow, _jwt, _hasher);

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsToken()
    {
        var card = ActiveCard();
        _cardRepo.GetByCardNumberAsync("4111111111111111", default).Returns(card);
        _hasher.Verify("1234", "hashed-1234").Returns(true);
        _jwt.GenerateToken("4111111111111111").Returns("jwt-token");

        var result = await CreateHandler().Handle(
            new LoginCommand("4111111111111111", "1234"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Token.Should().Be("jwt-token");
        card.FailedAttempts.Should().Be(0);
    }

    [Fact]
    public async Task Handle_CardNotFound_ReturnsNotFound()
    {
        _cardRepo.GetByCardNumberAsync("0000000000000000", default).Returns((Card?)null);

        var result = await CreateHandler().Handle(
            new LoginCommand("0000000000000000", "1234"), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.CardNotFound");
    }

    [Fact]
    public async Task Handle_BlockedCard_ReturnsCardBlocked()
    {
        var card = ActiveCard();
        card.IsBlocked = true;
        _cardRepo.GetByCardNumberAsync("4111111111111111", default).Returns(card);

        var result = await CreateHandler().Handle(
            new LoginCommand("4111111111111111", "1234"), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.CardBlocked");
    }

    [Fact]
    public async Task Handle_WrongPin_IncrementsFailedAttempts_ReturnsInvalidPin()
    {
        var card = ActiveCard();
        _cardRepo.GetByCardNumberAsync("4111111111111111", default).Returns(card);
        _hasher.Verify("wrong", "hashed-1234").Returns(false);

        var result = await CreateHandler().Handle(
            new LoginCommand("4111111111111111", "wrong"), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.InvalidPin");
        card.FailedAttempts.Should().Be(1);
    }

    [Fact]
    public async Task Handle_FourthWrongPin_BlocksCard_ReturnsCardBlocked()
    {
        var card = ActiveCard();
        card.FailedAttempts = 3;
        _cardRepo.GetByCardNumberAsync("4111111111111111", default).Returns(card);
        _hasher.Verify("wrong", "hashed-1234").Returns(false);

        var result = await CreateHandler().Handle(
            new LoginCommand("4111111111111111", "wrong"), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.CardBlocked");
        card.IsBlocked.Should().BeTrue();
        card.FailedAttempts.Should().Be(4);
    }

    [Fact]
    public async Task Handle_SuccessAfterFailures_ResetsFailedAttempts()
    {
        var card = ActiveCard();
        card.FailedAttempts = 2;
        _cardRepo.GetByCardNumberAsync("4111111111111111", default).Returns(card);
        _hasher.Verify("1234", "hashed-1234").Returns(true);
        _jwt.GenerateToken("4111111111111111").Returns("jwt-token");

        await CreateHandler().Handle(new LoginCommand("4111111111111111", "1234"), default);

        card.FailedAttempts.Should().Be(0);
    }
}
