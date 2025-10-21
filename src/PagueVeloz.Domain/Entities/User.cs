using PagueVeloz.Domain.ValueObjects;
using PagueVeloz.Domain.Events;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.Domain.Entities;

public class User : BaseEntity
{
    public string Name { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = string.Empty;
    public Money Balance { get; private set; } = Money.Zero;
    public bool IsActive { get; private set; } = true;
    public DateTime? LastLoginAt { get; private set; }

    public virtual ICollection<Transaction> SentTransactions { get; private set; } = new List<Transaction>();
    public virtual ICollection<Transaction> ReceivedTransactions { get; private set; } = new List<Transaction>();

    private User() { }

    public User(string name, Email email, string passwordHash)
    {
        SetName(name);
        Email = email ?? throw new ArgumentNullException(nameof(email));
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));
        
        AddDomainEvent(new UserCreatedEvent(Id, email.Value, name));
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nome não pode ser vazio");
        
        if (name.Length < 2 || name.Length > 100)
            throw new DomainException("Nome deve ter entre 2 e 100 caracteres");

        Name = name.Trim();
        UpdateTimestamp();
    }

    public void UpdatePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentNullException(nameof(newPasswordHash));

        PasswordHash = newPasswordHash;
        UpdateTimestamp();
        
        AddDomainEvent(new UserPasswordChangedEvent(Id));
    }

    public void AddMoney(Money amount)
    {
        if (amount.Amount <= 0)
            throw new DomainException("Valor deve ser positivo");

        Balance = Balance.Add(amount);
        UpdateTimestamp();
        
        AddDomainEvent(new UserBalanceChangedEvent(Id, Balance.Amount));
    }

    public void SubtractMoney(Money amount)
    {
        if (amount.Amount <= 0)
            throw new DomainException("Valor deve ser positivo");

        if (Balance.Amount < amount.Amount)
            throw new InsufficientBalanceException($"Saldo insuficiente. Saldo atual: {Balance.Amount:C}");

        Balance = Balance.Subtract(amount);
        UpdateTimestamp();
        
        AddDomainEvent(new UserBalanceChangedEvent(Id, Balance.Amount));
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdateTimestamp();
        
        AddDomainEvent(new UserDeactivatedEvent(Id));
    }

    public void Activate()
    {
        IsActive = true;
        UpdateTimestamp();
        
        AddDomainEvent(new UserActivatedEvent(Id));
    }

    public void RecordLogin()
    {
        LastLoginAt = DateTime.UtcNow;
        UpdateTimestamp();
    }

    public bool CanSendMoney(Money amount)
    {
        return IsActive && Balance.Amount >= amount.Amount;
    }
}
