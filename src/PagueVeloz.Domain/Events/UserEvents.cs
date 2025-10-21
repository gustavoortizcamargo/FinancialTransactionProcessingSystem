using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Events;

public abstract class BaseDomainEvent : IDomainEvent
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime OccurredOn { get; private set; } = DateTime.UtcNow;
}

public class UserCreatedEvent : BaseDomainEvent
{
    public Guid UserId { get; private set; }
    public string Email { get; private set; }
    public string Name { get; private set; }

    public UserCreatedEvent(Guid userId, string email, string name)
    {
        UserId = userId;
        Email = email;
        Name = name;
    }
}

public class UserPasswordChangedEvent : BaseDomainEvent
{
    public Guid UserId { get; private set; }

    public UserPasswordChangedEvent(Guid userId)
    {
        UserId = userId;
    }
}

public class UserBalanceChangedEvent : BaseDomainEvent
{
    public Guid UserId { get; private set; }
    public decimal NewBalance { get; private set; }

    public UserBalanceChangedEvent(Guid userId, decimal newBalance)
    {
        UserId = userId;
        NewBalance = newBalance;
    }
}

public class UserDeactivatedEvent : BaseDomainEvent
{
    public Guid UserId { get; private set; }

    public UserDeactivatedEvent(Guid userId)
    {
        UserId = userId;
    }
}

public class UserActivatedEvent : BaseDomainEvent
{
    public Guid UserId { get; private set; }

    public UserActivatedEvent(Guid userId)
    {
        UserId = userId;
    }
}