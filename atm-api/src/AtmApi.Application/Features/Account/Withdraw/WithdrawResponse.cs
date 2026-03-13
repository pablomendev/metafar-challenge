namespace AtmApi.Application.Features.Account.Withdraw;

public record WithdrawResponse(
    long AccountNumber,
    decimal Amount,
    decimal NewBalance,
    DateTime Timestamp);
