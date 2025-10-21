using PagueVeloz.Domain.Events;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Domain.Entities;

/// <summary>
/// Representa uma conta financeira que pode realizar operações de crédito, débito, reserva, captura e estorno.
/// Cada cliente pode ter múltiplas contas.
/// </summary>
public class Account : BaseEntity
{
    public string AccountId { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Money Balance { get; private set; } = null!;
    public Money ReservedBalance { get; private set; } = null!;
    public Money CreditLimit { get; private set; } = null!;
    public string Currency { get; private set; } = "BRL";
    public AccountStatus Status { get; private set; }
    
    public virtual User Customer { get; private set; } = null!;

    private Account() { }

    public Account(string accountId, Guid customerId, Money creditLimit, string currency = "BRL")
    {
        if (string.IsNullOrWhiteSpace(accountId))
            throw new DomainException("AccountId não pode ser vazio");

        AccountId = accountId;
        CustomerId = customerId;
        Balance = new Money(0, currency);
        ReservedBalance = new Money(0, currency);
        CreditLimit = creditLimit ?? throw new ArgumentNullException(nameof(creditLimit));
        Currency = currency;
        Status = AccountStatus.Active;

        AddDomainEvent(new AccountCreatedEvent(Id, accountId, customerId));
    }

    /// <summary>
    /// Calcula o saldo disponível (balance + credit_limit - reserved_balance)
    /// </summary>
    public Money GetAvailableBalance()
    {
        var available = Balance.Amount + CreditLimit.Amount - ReservedBalance.Amount;
        return new Money(available, Currency);
    }

    /// <summary>
    /// Operação de CRÉDITO: Adiciona valor ao saldo da conta
    /// </summary>
    public void Credit(Money amount, string referenceId)
    {
        ValidateAccountIsActive();
        ValidateCurrency(amount);

        if (amount.Amount <= 0)
            throw new DomainException("Valor do crédito deve ser positivo");

        Balance = new Money(Balance.Amount + amount.Amount, Currency);
        UpdateTimestamp();

        AddDomainEvent(new AccountCreditedEvent(Id, AccountId, amount.Amount, referenceId));
    }

    /// <summary>
    /// Operação de DÉBITO: Remove valor do saldo da conta
    /// Considera saldo disponível + limite de crédito - saldo reservado
    /// </summary>
    public void Debit(Money amount, string referenceId)
    {
        ValidateAccountIsActive();
        ValidateCurrency(amount);

        if (amount.Amount <= 0)
            throw new DomainException("Valor do débito deve ser positivo");

        var availableBalance = GetAvailableBalance();
        if (amount.Amount > availableBalance.Amount)
            throw new InsufficientBalanceException(
                $"Saldo insuficiente. Disponível: {availableBalance.Amount:C}, Solicitado: {amount.Amount:C}");

        Balance = new Money(Balance.Amount - amount.Amount, Currency);
        UpdateTimestamp();

        AddDomainEvent(new AccountDebitedEvent(Id, AccountId, amount.Amount, referenceId));
    }

    /// <summary>
    /// Operação de RESERVA: Move valor do saldo disponível para o saldo reservado
    /// Só pode ser feita com saldo disponível (sem usar limite de crédito)
    /// </summary>
    public void Reserve(Money amount, string referenceId)
    {
        ValidateAccountIsActive();
        ValidateCurrency(amount);

        if (amount.Amount <= 0)
            throw new DomainException("Valor da reserva deve ser positivo");

        // Reservas só podem ser feitas com saldo disponível (não usa limite de crédito)
        var availableForReserve = Balance.Amount - ReservedBalance.Amount;
        if (amount.Amount > availableForReserve)
            throw new InsufficientBalanceException(
                $"Saldo insuficiente para reserva. Disponível: {availableForReserve:C}, Solicitado: {amount.Amount:C}");

        ReservedBalance = new Money(ReservedBalance.Amount + amount.Amount, Currency);
        UpdateTimestamp();

        AddDomainEvent(new AccountReservedEvent(Id, AccountId, amount.Amount, referenceId));
    }

    /// <summary>
    /// Operação de CAPTURA: Confirma uma reserva, removendo do saldo reservado e do saldo total
    /// </summary>
    public void Capture(Money amount, string referenceId)
    {
        ValidateAccountIsActive();
        ValidateCurrency(amount);

        if (amount.Amount <= 0)
            throw new DomainException("Valor da captura deve ser positivo");

        if (amount.Amount > ReservedBalance.Amount)
            throw new DomainException(
                $"Saldo reservado insuficiente. Reservado: {ReservedBalance.Amount:C}, Solicitado: {amount.Amount:C}");

        ReservedBalance = new Money(ReservedBalance.Amount - amount.Amount, Currency);
        Balance = new Money(Balance.Amount - amount.Amount, Currency);
        UpdateTimestamp();

        AddDomainEvent(new AccountCapturedEvent(Id, AccountId, amount.Amount, referenceId));
    }

    /// <summary>
    /// Operação de ESTORNO: Reverte uma operação anterior, adicionando valor de volta ao saldo
    /// </summary>
    public void Reversal(Money amount, string referenceId, string originalTransactionId)
    {
        ValidateAccountIsActive();
        ValidateCurrency(amount);

        if (amount.Amount <= 0)
            throw new DomainException("Valor do estorno deve ser positivo");

        Balance = new Money(Balance.Amount + amount.Amount, Currency);
        UpdateTimestamp();

        AddDomainEvent(new AccountReversalEvent(Id, AccountId, amount.Amount, referenceId, originalTransactionId));
    }

    /// <summary>
    /// Cancela uma reserva, liberando o valor de volta para o saldo disponível
    /// </summary>
    public void CancelReservation(Money amount, string referenceId)
    {
        ValidateAccountIsActive();
        ValidateCurrency(amount);

        if (amount.Amount <= 0)
            throw new DomainException("Valor do cancelamento deve ser positivo");

        if (amount.Amount > ReservedBalance.Amount)
            throw new DomainException(
                $"Saldo reservado insuficiente. Reservado: {ReservedBalance.Amount:C}, Solicitado: {amount.Amount:C}");

        ReservedBalance = new Money(ReservedBalance.Amount - amount.Amount, Currency);
        UpdateTimestamp();

        AddDomainEvent(new AccountReservationCancelledEvent(Id, AccountId, amount.Amount, referenceId));
    }

    public void Activate()
    {
        if (Status == AccountStatus.Active)
            throw new DomainException("Conta já está ativa");

        Status = AccountStatus.Active;
        UpdateTimestamp();

        AddDomainEvent(new AccountStatusChangedEvent(Id, AccountId, Status));
    }

    public void Deactivate()
    {
        if (Status == AccountStatus.Inactive)
            throw new DomainException("Conta já está inativa");

        Status = AccountStatus.Inactive;
        UpdateTimestamp();

        AddDomainEvent(new AccountStatusChangedEvent(Id, AccountId, Status));
    }

    public void Block(string reason)
    {
        if (Status == AccountStatus.Blocked)
            throw new DomainException("Conta já está bloqueada");

        Status = AccountStatus.Blocked;
        UpdateTimestamp();

        AddDomainEvent(new AccountBlockedEvent(Id, AccountId, reason));
    }

    public void UpdateCreditLimit(Money newLimit)
    {
        ValidateCurrency(newLimit);

        if (newLimit.Amount < 0)
            throw new DomainException("Limite de crédito não pode ser negativo");

        CreditLimit = newLimit;
        UpdateTimestamp();

        AddDomainEvent(new AccountCreditLimitUpdatedEvent(Id, AccountId, newLimit.Amount));
    }

    private void ValidateAccountIsActive()
    {
        if (Status != AccountStatus.Active)
            throw new DomainException($"Conta não está ativa. Status: {Status}");
    }

    private void ValidateCurrency(Money amount)
    {
        if (amount.Currency != Currency)
            throw new DomainException($"Moeda incompatível. Esperado: {Currency}, Recebido: {amount.Currency}");
    }
}

public enum AccountStatus
{
    Active = 1,
    Inactive = 2,
    Blocked = 3
}
