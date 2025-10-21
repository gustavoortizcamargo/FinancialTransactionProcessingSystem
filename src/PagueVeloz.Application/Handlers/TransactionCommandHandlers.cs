using MediatR;
using PagueVeloz.Application.Commands.TransactionCommands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Services;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Application.Handlers;

public class CreateTransactionCommandHandler : IRequestHandler<CreateTransactionCommand, TransactionResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITransactionProcessingService _transactionProcessingService;
    private readonly IEventPublishingService _eventPublishingService;

    public CreateTransactionCommandHandler(
        IUnitOfWork unitOfWork,
        ITransactionProcessingService transactionProcessingService,
        IEventPublishingService eventPublishingService)
    {
        _unitOfWork = unitOfWork;
        _transactionProcessingService = transactionProcessingService;
        _eventPublishingService = eventPublishingService;
    }

    public async Task<TransactionResponse> Handle(CreateTransactionCommand request, CancellationToken cancellationToken)
    {
        var sender = await _unitOfWork.Users.GetByIdAsync(request.SenderId, cancellationToken);
        var receiver = await _unitOfWork.Users.GetByIdAsync(request.ReceiverId, cancellationToken);

        if (sender == null) throw new UserNotFoundException(request.SenderId);
        if (receiver == null) throw new UserNotFoundException(request.ReceiverId);

        if (!sender.IsActive) throw new DomainException("Remetente está inativo");
        if (!receiver.IsActive) throw new DomainException("Destinatário está inativo");

        var amount = new Money(request.Amount);

        if (!sender.CanSendMoney(amount))
            throw new InsufficientBalanceException($"Saldo insuficiente. Saldo atual: {sender.Balance.Amount:C}");

        var transaction = new Transaction(
            request.SenderId,
            request.ReceiverId,
            amount,
            request.Description ?? string.Empty,
            TransactionType.Transfer);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        
        try
        {
            await _unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var processed = await _transactionProcessingService.ProcessTransactionAsync(transaction, cancellationToken);

            if (processed)
            {
                await _unitOfWork.CommitTransactionAsync(cancellationToken);
                await _eventPublishingService.PublishAllAsync(transaction.DomainEvents, cancellationToken);
            }
            else
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new DomainException("Falha ao processar transaÃ§Ã£o");
            }
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        transaction.ClearDomainEvents();

        return MapToTransactionResponse(transaction);
    }

    private static TransactionResponse MapToTransactionResponse(Transaction transaction)
    {
        return new TransactionResponse(
            transaction.Id,
            transaction.SenderId,
            transaction.ReceiverId,
            transaction.Amount.Amount,
            transaction.Description,
            transaction.Type,
            transaction.Status,
            transaction.CreatedAt,
            transaction.ProcessedAt,
            transaction.FailureReason
        );
    }
}

public class DepositCommandHandler : IRequestHandler<DepositCommand, TransactionResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublishingService _eventPublishingService;

    public DepositCommandHandler(IUnitOfWork unitOfWork, IEventPublishingService eventPublishingService)
    {
        _unitOfWork = unitOfWork;
        _eventPublishingService = eventPublishingService;
    }

    public async Task<TransactionResponse> Handle(DepositCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.UserId, cancellationToken);
        
        if (user == null)
            throw new UserNotFoundException(request.UserId);

        if (!user.IsActive)
            throw new DomainException("Usuário está inativo");

        var amount = new Money(request.Amount);

        var transaction = new Transaction(
            request.UserId,
            request.UserId,  
            amount,
            request.Description ?? "Depósito",
            TransactionType.Deposit);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            user.AddMoney(amount);
            
            transaction.MarkAsProcessing();
            transaction.MarkAsCompleted();

            await _unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var allEvents = transaction.DomainEvents.Concat(user.DomainEvents);
            await _eventPublishingService.PublishAllAsync(allEvents, cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        transaction.ClearDomainEvents();
        user.ClearDomainEvents();

        return new TransactionResponse(
            transaction.Id,
            transaction.SenderId,
            transaction.ReceiverId,
            transaction.Amount.Amount,
            transaction.Description,
            transaction.Type,
            transaction.Status,
            transaction.CreatedAt,
            transaction.ProcessedAt,
            transaction.FailureReason
        );
    }
}
