using System.Data;
using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Domain.Common;
using AtmApi.Domain.Entities;
using AtmApi.Domain.Enums;
using AtmApi.Domain.ValueObjects;
using MediatR;

namespace AtmApi.Application.Features.Account.Withdraw;

public class WithdrawHandler(
    IAccountRepository accountRepo,
    ICardRepository cardRepo,
    ITransactionRepository transactionRepo,
    IUnitOfWork uow,
    ICacheService cache) : IRequestHandler<WithdrawCommand, Result<WithdrawResponse>>
{
    public async Task<Result<WithdrawResponse>> Handle(WithdrawCommand request, CancellationToken ct)
    {
        await using var tx = await uow.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var card = await cardRepo.GetByCardNumberAsync(request.CardNumber, ct);
        if (card is null)
            return Result<WithdrawResponse>.Failure("Atm.CardNotFound", "Tarjeta no encontrada.");

        var account = await accountRepo.GetByIdAsync(card.AccountId, ct);
        if (account is null)
            return Result<WithdrawResponse>.Failure("Atm.AccountNotFound", "Cuenta no encontrada.");

        var amount = Money.From(request.Amount);
        var withdrawal = account.Withdraw(amount);
        if (!withdrawal.IsSuccess)
            return Result<WithdrawResponse>.Failure(withdrawal.ErrorCode!, withdrawal.ErrorMessage!);

        var transaction = new Transaction
        {
            Amount = amount,
            Type = TransactionType.Withdrawal,
            Timestamp = account.LastWithdrawalDate!.Value,
            AccountId = account.Id,
            CardId = card.Id
        };
        transactionRepo.Add(transaction);

        await uow.SaveChangesAsync(ct);
        await cache.RemoveByPrefixAsync($"operations:{account.Id}:");
        await tx.CommitAsync(ct);

        return Result<WithdrawResponse>.Success(new WithdrawResponse(
            account.AccountNumber,
            amount.Amount,
            account.Balance.Amount,
            account.LastWithdrawalDate!.Value));
    }
}
