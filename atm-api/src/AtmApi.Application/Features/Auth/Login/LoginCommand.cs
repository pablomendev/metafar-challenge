using AtmApi.Application.Common;
using AtmApi.Domain.Common;

namespace AtmApi.Application.Features.Auth.Login;

public record LoginCommand(string CardNumber, string Pin) : ICommand<LoginResponse>
{
    public static Result<LoginCommand> Create(string cardNumber, string pin)
    {
        if (string.IsNullOrWhiteSpace(cardNumber) || cardNumber.Length > 19)
            return Result<LoginCommand>.Failure("Atm.ValidationError", "Número de tarjeta inválido.");

        if (string.IsNullOrWhiteSpace(pin) || pin.Length < 4 || pin.Length > 8)
            return Result<LoginCommand>.Failure("Atm.ValidationError", "PIN inválido.");

        return Result<LoginCommand>.Success(new LoginCommand(cardNumber, pin));
    }
}
