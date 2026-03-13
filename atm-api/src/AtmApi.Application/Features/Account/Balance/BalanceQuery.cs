using AtmApi.Application.Common;

namespace AtmApi.Application.Features.Account.Balance;

public record BalanceQuery(string CardNumber) : IQuery<BalanceResponse>;
