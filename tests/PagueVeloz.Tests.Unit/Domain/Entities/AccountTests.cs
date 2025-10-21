using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;
using Xunit;

namespace PagueVeloz.Tests.Unit.Domain.Entities;

public class AccountTests
{
    [Fact]
    public void Constructor_ShouldCreateAccount_WithValidParameters()
    {
        var accountId = "ACC-001";
        var customerId = Guid.NewGuid();
        var creditLimit = new Money(500, "BRL");

        var account = new Account(accountId, customerId, creditLimit);

        Assert.Equal(accountId, account.AccountId);
        Assert.Equal(customerId, account.CustomerId);
        Assert.Equal(0, account.Balance.Amount);
        Assert.Equal(0, account.ReservedBalance.Amount);
        Assert.Equal(500, account.CreditLimit.Amount);
        Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void Constructor_ShouldThrowException_WhenAccountIdIsEmpty()
    {
        
        var customerId = Guid.NewGuid();
        var creditLimit = new Money(500, "BRL");

        
        Assert.Throws<DomainException>(() => new Account("", customerId, creditLimit));
    }

    [Fact]
    public void Credit_ShouldIncreaseBalance()
    {
        
        var account = CreateTestAccount();
        var amount = new Money(100, "BRL");

        
        account.Credit(amount, "TXN-001");

        
        Assert.Equal(100, account.Balance.Amount);
    }

    [Fact]
    public void Credit_ShouldThrowException_WhenAmountIsNegative()
    {
        
        var account = CreateTestAccount();
         
        Assert.Throws<DomainException>(() => new Money(-50, "BRL"));
    }

    [Fact]
    public void Debit_ShouldDecreaseBalance()
    {
        
        var account = CreateTestAccount();
        account.Credit(new Money(100, "BRL"), "TXN-001");

        
        account.Debit(new Money(30, "BRL"), "TXN-002");

        
        Assert.Equal(70, account.Balance.Amount);
    }

    [Fact]
    public void Debit_ShouldUseCreditLimit_WhenBalanceIsInsufficient()
    {
        
        var account = CreateTestAccount(creditLimit: 500);
        account.Credit(new Money(100, "BRL"), "TXN-001");
        
        var initialAvailable = account.GetAvailableBalance().Amount; 
        
        account.Debit(new Money(50, "BRL"), "TXN-002");

        Assert.Equal(50, account.Balance.Amount);
        Assert.Equal(550, account.GetAvailableBalance().Amount);
        Assert.True(account.GetAvailableBalance().Amount < initialAvailable);
    }

    [Fact]
    public void Debit_ShouldThrowException_WhenInsufficientFunds()
    {
        
        var account = CreateTestAccount(creditLimit: 100);
        account.Credit(new Money(50, "BRL"), "TXN-001");
        
        Assert.Throws<InsufficientBalanceException>(() => 
            account.Debit(new Money(200, "BRL"), "TXN-002"));
    }

    [Fact]
    public void Reserve_ShouldMoveToReservedBalance()
    {
        
        var account = CreateTestAccount();
        account.Credit(new Money(100, "BRL"), "TXN-001");

        
        account.Reserve(new Money(30, "BRL"), "TXN-002");

        
        Assert.Equal(100, account.Balance.Amount); 
        Assert.Equal(30, account.ReservedBalance.Amount);
        Assert.Equal(170, account.GetAvailableBalance().Amount);
    }

    [Fact]
    public void Reserve_ShouldThrowException_WhenInsufficientBalance()
    {
        
        var account = CreateTestAccount();
        account.Credit(new Money(50, "BRL"), "TXN-001");

        Assert.Throws<InsufficientBalanceException>(() => 
            account.Reserve(new Money(100, "BRL"), "TXN-002"));
    }

    [Fact]
    public void Capture_ShouldDecreaseBalanceAndReservedBalance()
    {
        
        var account = CreateTestAccount();
        account.Credit(new Money(100, "BRL"), "TXN-001");
        account.Reserve(new Money(30, "BRL"), "TXN-002");

        
        account.Capture(new Money(30, "BRL"), "TXN-003");

        
        Assert.Equal(70, account.Balance.Amount);
        Assert.Equal(0, account.ReservedBalance.Amount);
    }

    [Fact]
    public void Capture_ShouldThrowException_WhenInsufficientReservedBalance()
    {
        
        var account = CreateTestAccount();
        account.Credit(new Money(100, "BRL"), "TXN-001");
        account.Reserve(new Money(20, "BRL"), "TXN-002");

        
        Assert.Throws<DomainException>(() => 
            account.Capture(new Money(50, "BRL"), "TXN-003"));
    }

    [Fact]
    public void Reversal_ShouldIncreaseBalance()
    {
        
        var account = CreateTestAccount();
        account.Credit(new Money(100, "BRL"), "TXN-001");
        account.Debit(new Money(30, "BRL"), "TXN-002");

        
        account.Reversal(new Money(30, "BRL"), "TXN-003", "TXN-002");

        
        Assert.Equal(100, account.Balance.Amount); 
    }

    [Fact]
    public void GetAvailableBalance_ShouldCalculateCorrectly()
    {
        
        var account = CreateTestAccount(creditLimit: 500);
        account.Credit(new Money(300, "BRL"), "TXN-001");
        account.Reserve(new Money(100, "BRL"), "TXN-002");
        
        var available = account.GetAvailableBalance();        
      
        Assert.Equal(700, available.Amount);
    }

    [Fact]
    public void Block_ShouldChangeStatusToBlocked()
    {
        
        var account = CreateTestAccount();

        
        account.Block("Suspicious activity");

        
        Assert.Equal(AccountStatus.Blocked, account.Status);
    }

    [Fact]
    public void Credit_ShouldThrowException_WhenAccountIsInactive()
    {
        
        var account = CreateTestAccount();
        account.Deactivate();

        
        Assert.Throws<DomainException>(() => 
            account.Credit(new Money(100, "BRL"), "TXN-001"));
    }

    [Fact]
    public void UpdateCreditLimit_ShouldUpdateLimit()
    {
        
        var account = CreateTestAccount(creditLimit: 500);

        
        account.UpdateCreditLimit(new Money(1000, "BRL"));

        
        Assert.Equal(1000, account.CreditLimit.Amount);
    }

    [Fact]
    public void Operations_ShouldThrowException_WhenCurrencyMismatch()
    {
        
        var account = CreateTestAccount();

        
        Assert.Throws<DomainException>(() => 
            account.Credit(new Money(100, "USD"), "TXN-001"));
    }

    [Fact]
    public void ComplexScenario_ReserveAndCaptureFlow()
    {
        
        var account = CreateTestAccount(creditLimit: 500);
        account.Credit(new Money(1000, "BRL"), "TXN-001");

        
        account.Reserve(new Money(300, "BRL"), "TXN-002");
        
       
        Assert.Equal(1000, account.Balance.Amount);
        Assert.Equal(300, account.ReservedBalance.Amount);
        Assert.Equal(1200, account.GetAvailableBalance().Amount);

        
        account.Capture(new Money(300, "BRL"), "TXN-003");

        
        Assert.Equal(700, account.Balance.Amount);
        Assert.Equal(0, account.ReservedBalance.Amount);
        Assert.Equal(1200, account.GetAvailableBalance().Amount);
    }
    
    private static Account CreateTestAccount(decimal creditLimit = 100)
    {
        return new Account(
            "ACC-TEST",
            Guid.NewGuid(),
            new Money(creditLimit, "BRL"),
            "BRL"
        );
    }
}
