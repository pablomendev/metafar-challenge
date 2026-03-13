using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Domain.Common;
using MediatR;

namespace AtmApi.Application.Features.Auth.Login;

public class LoginHandler(
    ICardRepository cardRepo,
    IUnitOfWork uow,
    IJwtService jwtService,
    IPasswordHasher passwordHasher) : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken ct)
    {
        var card = await cardRepo.GetByCardNumberAsync(request.CardNumber, ct);

        if (card is null)
            return Result<LoginResponse>.Failure("Atm.CardNotFound", "Tarjeta no encontrada.");

        if (card.IsBlocked)
            return Result<LoginResponse>.Failure("Atm.CardBlocked", "La tarjeta está bloqueada.");

        if (!passwordHasher.Verify(request.Pin, card.PinHash))
        {
            card.FailedAttempts++;
            if (card.FailedAttempts >= 4)
                card.IsBlocked = true;

            cardRepo.Update(card);
            await uow.SaveChangesAsync(ct);

            return card.IsBlocked
                ? Result<LoginResponse>.Failure("Atm.CardBlocked", "La tarjeta ha sido bloqueada tras múltiples intentos fallidos.")
                : Result<LoginResponse>.Failure("Atm.InvalidPin", "PIN incorrecto.");
        }

        card.FailedAttempts = 0;
        cardRepo.Update(card);
        await uow.SaveChangesAsync(ct);

        var token = jwtService.GenerateToken(card.CardNumber);
        return Result<LoginResponse>.Success(new LoginResponse(token));
    }
}
