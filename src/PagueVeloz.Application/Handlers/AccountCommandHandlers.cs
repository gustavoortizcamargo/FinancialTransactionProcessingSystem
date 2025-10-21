using MediatR;
using PagueVeloz.Application.Commands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Services;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Application.Handlers;

public class CreateAccountCommandHandler : IRequestHandler<CreateAccountCommand, AccountResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublishingService _eventPublishingService;

    public CreateAccountCommandHandler(IUnitOfWork unitOfWork, IEventPublishingService eventPublishingService)
    {
        _unitOfWork = unitOfWork;
        _eventPublishingService = eventPublishingService;
    }

    public async Task<AccountResponse> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
    {
        var existingAccount = await _unitOfWork.Accounts.GetByAccountIdAsync(request.AccountId, cancellationToken);
        if (existingAccount != null)
            throw new DomainException($"Conta com ID {request.AccountId} já existe");

        var customer = await _unitOfWork.Users.GetByIdAsync(request.CustomerId, cancellationToken);
        if (customer == null)
            throw new UserNotFoundException(request.CustomerId);

        var creditLimit = new Money(request.CreditLimit / 100m, request.Currency);

        var account = new Account(request.AccountId, request.CustomerId, creditLimit, request.Currency);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        
        try
        {
            await _unitOfWork.Accounts.AddAsync(account, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            await _eventPublishingService.PublishAllAsync(account.DomainEvents, cancellationToken);
            account.ClearDomainEvents();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        return MapToAccountResponse(account);
    }

    private static AccountResponse MapToAccountResponse(Account account)
    {
        return new AccountResponse
        {
            Id = account.Id,
            AccountId = account.AccountId,
            CustomerId = account.CustomerId,
            Balance = (long)(account.Balance.Amount * 100), 
            ReservedBalance = (long)(account.ReservedBalance.Amount * 100),
            AvailableBalance = (long)(account.GetAvailableBalance().Amount * 100),
            CreditLimit = (long)(account.CreditLimit.Amount * 100),
            Currency = account.Currency,
            Status = account.Status.ToString(),
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.UpdatedAt
        };
    }
}

public class ProcessFinancialOperationCommandHandler : IRequestHandler<ProcessFinancialOperationCommand, FinancialOperationResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublishingService _eventPublishingService;

    public ProcessFinancialOperationCommandHandler(
        IUnitOfWork unitOfWork,
        IEventPublishingService eventPublishingService)
    {
        _unitOfWork = unitOfWork;
        _eventPublishingService = eventPublishingService;
    }

    public async Task<FinancialOperationResponse> Handle(ProcessFinancialOperationCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        if (string.IsNullOrWhiteSpace(request.AccountId))
            throw new DomainException("AccountId é obrigatório");

        if (string.IsNullOrWhiteSpace(request.ReferenceId))
            throw new DomainException("ReferenceId é obrigatório");

        if (request.Amount <= 0)
            throw new DomainException("Amount deve ser maior que zero");

        var existingTransaction = await _unitOfWork.Transactions
            .FirstOrDefaultAsync(t => t.ExternalTransactionId == request.ReferenceId, cancellationToken);
        
        if (existingTransaction != null)
        {
            var existingAccount = await _unitOfWork.Accounts.GetByAccountIdAsync(request.AccountId, cancellationToken);
            if (existingAccount != null)
            {
                return CreateResponse(
                    existingTransaction.Id.ToString(),
                    "success",
                    existingAccount,
                    null
                );
            }
        }

        var account = await _unitOfWork.Accounts.GetByAccountIdWithLockAsync(request.AccountId, cancellationToken);
        if (account == null)
            throw new DomainException($"Conta {request.AccountId} não encontrada");

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var amount = new Money(request.Amount / 100m, request.Currency);

            var operation = request.Operation.ToLowerInvariant();
            switch (operation)
            {
                case "credit":
                    account.Credit(amount, request.ReferenceId);
                    break;

                case "debit":
                    account.Debit(amount, request.ReferenceId);
                    break;

                case "reserve":
                    account.Reserve(amount, request.ReferenceId);
                    break;

                case "capture":
                    account.Capture(amount, request.ReferenceId);
                    break;

                case "reversal":
                    if (string.IsNullOrWhiteSpace(request.OriginalTransactionId))
                        throw new DomainException("OriginalTransactionId é obrigatório para estornos");
                    account.Reversal(amount, request.ReferenceId, request.OriginalTransactionId);
                    break;

                case "transfer":
                    if (string.IsNullOrWhiteSpace(request.TargetAccountId))
                        throw new DomainException("TargetAccountId é obrigatório para transferências");
                    
                    var targetAccount = await _unitOfWork.Accounts.GetByAccountIdWithLockAsync(request.TargetAccountId, cancellationToken);
                    if (targetAccount == null)
                        throw new DomainException($"Conta destino {request.TargetAccountId} não encontrada");

                    account.Debit(amount, request.ReferenceId);
                    targetAccount.Credit(amount, request.ReferenceId);
                    
                    await _unitOfWork.Accounts.UpdateAsync(targetAccount, cancellationToken);
                    break;

                default:
                    throw new DomainException($"Operação não suportada: {request.Operation}");
            }

            await _unitOfWork.Accounts.UpdateAsync(account, cancellationToken);

            var senderId = account.CustomerId;
            var receiverId = senderId;
            if (request.Operation.Equals("transfer", StringComparison.OrdinalIgnoreCase))
            {
                // targetAccount foi carregada dentro do case "transfer"
                // Precisamos garantir que o receiverId seja do dono da conta destino
                // Como a variável está no escopo do case, recalculamos a partir do request
                var target = await _unitOfWork.Accounts.GetByAccountIdAsync(request.TargetAccountId!, cancellationToken);
                receiverId = target?.CustomerId ?? senderId;
            }

            var transaction = CreateTransactionRecord(request, senderId, receiverId);
            transaction.MarkAsProcessing();
            transaction.MarkAsCompleted(request.ReferenceId);
            
            await _unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var allEvents = account.DomainEvents.Concat(transaction.DomainEvents);
            await _eventPublishingService.PublishAllAsync(allEvents, cancellationToken);
            
            account.ClearDomainEvents();
            transaction.ClearDomainEvents();

            return CreateResponse(transaction.Id.ToString(), "success", account, null);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);

            try
            {
                var senderIdFailed = account?.CustomerId ?? Guid.Empty;
                var receiverIdFailed = senderIdFailed;
                if (request.Operation.Equals("transfer", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(request.TargetAccountId))
                {
                    var target = await _unitOfWork.Accounts.GetByAccountIdAsync(request.TargetAccountId!, cancellationToken);
                    receiverIdFailed = target?.CustomerId ?? senderIdFailed;
                }

                var failedTransaction = CreateTransactionRecord(request, senderIdFailed, receiverIdFailed);
                failedTransaction.MarkAsProcessing();
                failedTransaction.MarkAsFailed(ex.Message);
                
                await _unitOfWork.Transactions.AddAsync(failedTransaction, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
            }

            return CreateResponse(Guid.NewGuid().ToString(), "failed", account, ex.Message);
        }
    }

    private Transaction CreateTransactionRecord(FinancialOperationRequest request, Guid senderId, Guid receiverId)
    {
        var amount = new Money(request.Amount / 100m, request.Currency);
        var description = request.Metadata?.ContainsKey("description") == true
            ? request.Metadata["description"]?.ToString() ?? string.Empty
            : $"{request.Operation} operation";

        var isTransfer = request.Operation.Equals("transfer", StringComparison.OrdinalIgnoreCase);
        var transactionType = isTransfer
            ? (senderId == receiverId ? TransactionType.Withdrawal : TransactionType.Transfer)
            : request.Operation.ToLowerInvariant() switch
            {
                "credit" or "reversal" => TransactionType.Deposit,
                "debit" or "reserve" or "capture" => TransactionType.Withdrawal,
                _ => TransactionType.Deposit
            };

        return new Transaction(senderId, receiverId, amount, description, transactionType);
    }

    private FinancialOperationResponse CreateResponse(
        string transactionId,
        string status,
        Account account,
        string? errorMessage)
    {
        return new FinancialOperationResponse
        {
            TransactionId = transactionId,
            Status = status,
            Balance = (long)(account.Balance.Amount * 100),
            ReservedBalance = (long)(account.ReservedBalance.Amount * 100),
            AvailableBalance = (long)(account.GetAvailableBalance().Amount * 100),
            Timestamp = DateTime.UtcNow,
            ErrorMessage = errorMessage
        };
    }
}
