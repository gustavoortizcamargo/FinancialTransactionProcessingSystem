using PagueVeloz.Domain.ValueObjects;
using PagueVeloz.Domain.Events;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.Domain.Entities;

public class Transaction : BaseEntity
{
    public Guid SenderId { get; private set; }
    public Guid ReceiverId { get; private set; }
    public Money Amount { get; private set; } = null!;
    public string Description { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; }
    public string? ExternalTransactionId { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? FailureReason { get; private set; }
    public int RetryCount { get; private set; } = 0;

    public virtual User Sender { get; private set; } = null!;
    public virtual User Receiver { get; private set; } = null!;

    private Transaction() { }

    public Transaction(Guid senderId, Guid receiverId, Money amount, string description, TransactionType type)
    {
        SenderId = senderId;
        ReceiverId = receiverId;
        Amount = amount ?? throw new ArgumentNullException(nameof(amount));
        SetDescription(description);
        Type = type;
        Status = TransactionStatus.Pending;

        if (type == TransactionType.Transfer && senderId == receiverId)
            throw new DomainException("Usuário não pode transferir dinheiro para si mesmo");

        if (amount.Amount <= 0)
            throw new DomainException("Valor da transação deve ser positivo");

        AddDomainEvent(new TransactionCreatedEvent(Id, senderId, receiverId, amount.Amount, type));
    }

    public void SetDescription(string description)
    {
        if (description?.Length > 500)
            throw new DomainException("Descrição deve ter no máximo 500 caracteres");

        Description = description?.Trim() ?? string.Empty;
        UpdateTimestamp();
    }

    public void MarkAsProcessing()
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainException($"Transação não pode ser processada. Status atual: {Status}");

        Status = TransactionStatus.Processing;
        UpdateTimestamp();
        
        AddDomainEvent(new TransactionStatusChangedEvent(Id, Status));
    }

    public void MarkAsCompleted(string? externalTransactionId = null)
    {
        if (Status != TransactionStatus.Processing)
            throw new DomainException($"Apenas transações em processamento podem ser concluídas. Status atual: {Status}");

        Status = TransactionStatus.Completed;
        ExternalTransactionId = externalTransactionId;
        ProcessedAt = DateTime.UtcNow;
        UpdateTimestamp();
        
        AddDomainEvent(new TransactionCompletedEvent(Id, SenderId, ReceiverId, Amount.Amount));
    }

    public void MarkAsFailed(string failureReason)
    {
        if (Status == TransactionStatus.Completed)
            throw new DomainException("Transação já foi concluída e não pode ser marcada como falha");

        Status = TransactionStatus.Failed;
        FailureReason = failureReason ?? throw new ArgumentNullException(nameof(failureReason));
        ProcessedAt = DateTime.UtcNow;
        UpdateTimestamp();
        
        AddDomainEvent(new TransactionFailedEvent(Id, SenderId, ReceiverId, failureReason));
    }

    public void MarkAsCancelled(string reason)
    {
        if (Status == TransactionStatus.Completed)
            throw new DomainException("Transação concluída não pode ser cancelada");

        Status = TransactionStatus.Cancelled;
        FailureReason = reason;
        UpdateTimestamp();
        
        AddDomainEvent(new TransactionCancelledEvent(Id, reason));
    }

    public void IncrementRetryCount()
    {
        RetryCount++;
        UpdateTimestamp();
    }

    public bool CanRetry()
    {
        return Status == TransactionStatus.Failed && RetryCount < 3;
    }

    public void ResetForRetry()
    {
        if (!CanRetry())
            throw new DomainException("Transação não pode ser reprocessada");

        Status = TransactionStatus.Pending;
        FailureReason = null;
        ProcessedAt = null;
        UpdateTimestamp();
    }
}

public enum TransactionType
{
    Transfer = 1,
    Deposit = 2,
    Withdrawal = 3
}

public enum TransactionStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4,
    Cancelled = 5
}
