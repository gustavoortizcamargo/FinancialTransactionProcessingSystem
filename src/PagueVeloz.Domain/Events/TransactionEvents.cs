using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Events;

public class TransactionCreatedEvent : BaseDomainEvent
{
    public Guid TransactionId { get; private set; }
    public Guid SenderId { get; private set; }
    public Guid ReceiverId { get; private set; }
    public decimal Amount { get; private set; }
    public TransactionType Type { get; private set; }

    public TransactionCreatedEvent(Guid transactionId, Guid senderId, Guid receiverId, decimal amount, TransactionType type)
    {
        TransactionId = transactionId;
        SenderId = senderId;
        ReceiverId = receiverId;
        Amount = amount;
        Type = type;
    }
}

public class TransactionStatusChangedEvent : BaseDomainEvent
{
    public Guid TransactionId { get; private set; }
    public TransactionStatus NewStatus { get; private set; }

    public TransactionStatusChangedEvent(Guid transactionId, TransactionStatus newStatus)
    {
        TransactionId = transactionId;
        NewStatus = newStatus;
    }
}

public class TransactionCompletedEvent : BaseDomainEvent
{
    public Guid TransactionId { get; private set; }
    public Guid SenderId { get; private set; }
    public Guid ReceiverId { get; private set; }
    public decimal Amount { get; private set; }

    public TransactionCompletedEvent(Guid transactionId, Guid senderId, Guid receiverId, decimal amount)
    {
        TransactionId = transactionId;
        SenderId = senderId;
        ReceiverId = receiverId;
        Amount = amount;
    }
}

public class TransactionFailedEvent : BaseDomainEvent
{
    public Guid TransactionId { get; private set; }
    public Guid SenderId { get; private set; }
    public Guid ReceiverId { get; private set; }
    public string FailureReason { get; private set; }

    public TransactionFailedEvent(Guid transactionId, Guid senderId, Guid receiverId, string failureReason)
    {
        TransactionId = transactionId;
        SenderId = senderId;
        ReceiverId = receiverId;
        FailureReason = failureReason;
    }
}

public class TransactionCancelledEvent : BaseDomainEvent
{
    public Guid TransactionId { get; private set; }
    public string Reason { get; private set; }

    public TransactionCancelledEvent(Guid transactionId, string reason)
    {
        TransactionId = transactionId;
        Reason = reason;
    }
}