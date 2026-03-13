using AtmApi.Application.Common;
using AtmApi.Domain.Common;

namespace AtmApi.Application.Features.Account.Withdraw;

public record WithdrawCommand(string CardNumber, decimal Amount) : ICommand<WithdrawResponse>
{
    public static Result<WithdrawCommand> Create(string cardNumber, decimal amount)
    {
        if (amount <= 0)
            return Result<WithdrawCommand>.Failure("Atm.InvalidAmount", "El monto debe ser mayor a cero.");

        return Result<WithdrawCommand>.Success(new WithdrawCommand(cardNumber, amount));
    }
}
