using Microsoft.Extensions.Logging;
using Polly;
using PagueVeloz.Application.Services;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Domain.ValueObjects;
using PagueVeloz.Infrastructure.Resilience;

namespace PagueVeloz.Infrastructure.Services;

public class TransactionProcessingService : ITransactionProcessingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublishingService _eventPublishingService;
    private readonly ILogger<TransactionProcessingService> _logger;
    private readonly ResiliencePipeline _retryPolicy;
    private readonly ResiliencePipeline _databasePolicy;

    public TransactionProcessingService(
        IUnitOfWork unitOfWork, 
        IEventPublishingService eventPublishingService,
        ILogger<TransactionProcessingService> logger)
    {
        _unitOfWork = unitOfWork;
        _eventPublishingService = eventPublishingService;
        _logger = logger;
        _retryPolicy = ResiliencePolicies.GetRetryPolicy(logger);
        _databasePolicy = ResiliencePolicies.GetDatabasePolicy(logger);
    }

    public async Task<bool> ProcessTransactionAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _retryPolicy.ExecuteAsync(async (ct) =>
            {
                return await ProcessTransactionInternalAsync(transaction, ct);
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            await HandleTransactionFailureAsync(transaction, ex.Message, cancellationToken);
            return false;
        }
    }

    public async Task<bool> RetryTransactionAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        if (!transaction.CanRetry())
            throw new DomainException("TransaÃ§Ã£o nÃ£o pode ser reprocessada");

        transaction.ResetForRetry();
        transaction.IncrementRetryCount();

        return await ProcessTransactionAsync(transaction, cancellationToken);
    }

    private async Task<bool> ProcessTransactionInternalAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        transaction.MarkAsProcessing();
        
        await _databasePolicy.ExecuteAsync(async (ct) =>
        {
            await _unitOfWork.Transactions.UpdateAsync(transaction, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        switch (transaction.Type)
        {
            case TransactionType.Transfer:
                return await ProcessTransferAsync(transaction, cancellationToken);
            
            case TransactionType.Deposit:
                return await ProcessDepositAsync(transaction, cancellationToken);
            
            case TransactionType.Withdrawal:
                return await ProcessWithdrawalAsync(transaction, cancellationToken);
            
            default:
                throw new DomainException($"Tipo de transaÃ§Ã£o nÃ£o suportado: {transaction.Type}");
        }
    }

    private async Task<bool> ProcessTransferAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        var sender = await _unitOfWork.Users.GetByIdAsync(transaction.SenderId, cancellationToken);
        var receiver = await _unitOfWork.Users.GetByIdAsync(transaction.ReceiverId, cancellationToken);

        if (sender == null || receiver == null)
        {
            await HandleTransactionFailureAsync(transaction, "UsuÃ¡rio nÃ£o encontrado", cancellationToken);
            return false;
        }

        if (!sender.CanSendMoney(transaction.Amount))
        {
            await HandleTransactionFailureAsync(transaction, "Saldo insuficiente", cancellationToken);
            return false;
        }

        await _databasePolicy.ExecuteAsync(async (ct) =>
        {
            sender.SubtractMoney(transaction.Amount);
            
            receiver.AddMoney(transaction.Amount);

            await _unitOfWork.Users.UpdateAsync(sender, cancellationToken);
            await _unitOfWork.Users.UpdateAsync(receiver, cancellationToken);

            var externalTransactionId = Guid.NewGuid().ToString();
            transaction.MarkAsCompleted(externalTransactionId);
            
            await _unitOfWork.Transactions.UpdateAsync(transaction, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        var allEvents = transaction.DomainEvents
            .Concat(sender.DomainEvents)
            .Concat(receiver.DomainEvents);
            
        await _eventPublishingService.PublishAllAsync(allEvents, cancellationToken);

        return true;
    }

    private async Task<bool> ProcessDepositAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(transaction.ReceiverId, cancellationToken);
        
        if (user == null)
        {
            await HandleTransactionFailureAsync(transaction, "UsuÃ¡rio nÃ£o encontrado", cancellationToken);
            return false;
        }

        await _databasePolicy.ExecuteAsync(async (ct) =>
        {
            user.AddMoney(transaction.Amount);
            
            await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
            
            var externalTransactionId = Guid.NewGuid().ToString();
            transaction.MarkAsCompleted(externalTransactionId);
            
            await _unitOfWork.Transactions.UpdateAsync(transaction, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        var allEvents = transaction.DomainEvents.Concat(user.DomainEvents);
        await _eventPublishingService.PublishAllAsync(allEvents, cancellationToken);

        return true;
    }

    private async Task<bool> ProcessWithdrawalAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(transaction.SenderId, cancellationToken);
        
        if (user == null)
        {
            await HandleTransactionFailureAsync(transaction, "UsuÃ¡rio nÃ£o encontrado", cancellationToken);
            return false;
        }

        if (!user.CanSendMoney(transaction.Amount))
        {
            await HandleTransactionFailureAsync(transaction, "Saldo insuficiente", cancellationToken);
            return false;
        }

        await _databasePolicy.ExecuteAsync(async (ct) =>
        {
            user.SubtractMoney(transaction.Amount);
            
            await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
            
            var externalTransactionId = Guid.NewGuid().ToString();
            transaction.MarkAsCompleted(externalTransactionId);
            
            await _unitOfWork.Transactions.UpdateAsync(transaction, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        var allEvents = transaction.DomainEvents.Concat(user.DomainEvents);
        await _eventPublishingService.PublishAllAsync(allEvents, cancellationToken);

        return true;
    }

    private async Task HandleTransactionFailureAsync(Transaction transaction, string failureReason, CancellationToken cancellationToken)
    {
        transaction.MarkAsFailed(failureReason);
        
        await _databasePolicy.ExecuteAsync(async (ct) =>
        {
            await _unitOfWork.Transactions.UpdateAsync(transaction, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        await _eventPublishingService.PublishAllAsync(transaction.DomainEvents, cancellationToken);
    }
}
