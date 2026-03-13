namespace AtmApi.Application.Features.Account.Balance;

public record BalanceResponse(
    string UserName,
    long AccountNumber,
    decimal Balance,
    DateTime? LastWithdrawalDate);
