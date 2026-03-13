using AtmApi.Application.Repositories;
using AtmApi.Domain.Common;
using MediatR;

namespace AtmApi.Application.Features.Account.Balance;

public class BalanceHandler(IAccountRepository accountRepo)
    : IRequestHandler<BalanceQuery, Result<BalanceResponse>>
{
    public async Task<Result<BalanceResponse>> Handle(BalanceQuery request, CancellationToken ct)
    {
        var account = await accountRepo.GetByCardNumberAsync(request.CardNumber, ct);

        if (account is null)
            return Result<BalanceResponse>.Failure("Atm.CardNotFound", "Tarjeta no encontrada.");

        return Result<BalanceResponse>.Success(new BalanceResponse(
            account.User.Name,
            account.AccountNumber,
            account.Balance.Amount,
            account.LastWithdrawalDate));
    }
}
