using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Events;

public class AccountCreatedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public Guid CustomerId { get; private set; }

    public AccountCreatedEvent(Guid accountEntityId, string accountId, Guid customerId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        CustomerId = customerId;
    }
}

public class AccountCreditedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceId { get; private set; }

    public AccountCreditedEvent(Guid accountEntityId, string accountId, decimal amount, string referenceId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Amount = amount;
        ReferenceId = referenceId;
    }
}

public class AccountDebitedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceId { get; private set; }

    public AccountDebitedEvent(Guid accountEntityId, string accountId, decimal amount, string referenceId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Amount = amount;
        ReferenceId = referenceId;
    }
}

public class AccountReservedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceId { get; private set; }

    public AccountReservedEvent(Guid accountEntityId, string accountId, decimal amount, string referenceId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Amount = amount;
        ReferenceId = referenceId;
    }
}

public class AccountCapturedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceId { get; private set; }

    public AccountCapturedEvent(Guid accountEntityId, string accountId, decimal amount, string referenceId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Amount = amount;
        ReferenceId = referenceId;
    }
}

public class AccountReversalEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceId { get; private set; }
    public string OriginalTransactionId { get; private set; }

    public AccountReversalEvent(Guid accountEntityId, string accountId, decimal amount, string referenceId, string originalTransactionId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Amount = amount;
        ReferenceId = referenceId;
        OriginalTransactionId = originalTransactionId;
    }
}

public class AccountReservationCancelledEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string ReferenceId { get; private set; }

    public AccountReservationCancelledEvent(Guid accountEntityId, string accountId, decimal amount, string referenceId)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Amount = amount;
        ReferenceId = referenceId;
    }
}

public class AccountStatusChangedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public AccountStatus Status { get; private set; }

    public AccountStatusChangedEvent(Guid accountEntityId, string accountId, AccountStatus status)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Status = status;
    }
}

public class AccountBlockedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public string Reason { get; private set; }

    public AccountBlockedEvent(Guid accountEntityId, string accountId, string reason)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        Reason = reason;
    }
}

public class AccountCreditLimitUpdatedEvent : BaseDomainEvent
{
    public Guid AccountEntityId { get; private set; }
    public string AccountId { get; private set; }
    public decimal NewLimit { get; private set; }

    public AccountCreditLimitUpdatedEvent(Guid accountEntityId, string accountId, decimal newLimit)
    {
        AccountEntityId = accountEntityId;
        AccountId = accountId;
        NewLimit = newLimit;
    }
}
