using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;
using Xunit;

namespace PagueVeloz.Tests.Unit.Domain.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void Constructor_ShouldCreateMoney_WithValidAmount()
    {
        var money = new Money(100.50m, "BRL");

        Assert.Equal(100.50m, money.Amount);
        Assert.Equal("BRL", money.Currency);
    }

    [Fact]
    public void Constructor_ShouldThrowException_WhenAmountIsNegative()
    {
        Assert.Throws<DomainException>(() => new Money(-50, "BRL"));
    }

    [Fact]
    public void Constructor_ShouldUseDefaultCurrency_WhenNotSpecified()
    {
        var money = new Money(100);

        Assert.Equal("BRL", money.Currency);
    }

    [Fact]
    public void Constructor_ShouldRoundToTwoDecimalPlaces()
    {
        var money = new Money(100.556m, "BRL");

        Assert.Equal(100.56m, money.Amount);
    }

    [Fact]
    public void Add_ShouldSumTwoMoneyValues()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(50, "BRL");

        var result = money1.Add(money2);

        Assert.Equal(150, result.Amount);
        Assert.Equal("BRL", result.Currency);
    }

    [Fact]
    public void Add_ShouldThrowException_WhenCurrenciesDifferent()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(50, "USD");

        Assert.Throws<DomainException>(() => money1.Add(money2));
    }

    [Fact]
    public void Subtract_ShouldSubtractTwoMoneyValues()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(30, "BRL");

        var result = money1.Subtract(money2);

        Assert.Equal(70, result.Amount);
    }

    [Fact]
    public void Subtract_ShouldThrowException_WhenResultIsNegative()
    {
        var money1 = new Money(50, "BRL");
        var money2 = new Money(100, "BRL");

        Assert.Throws<DomainException>(() => money1.Subtract(money2));
    }

    [Fact]
    public void Multiply_ShouldMultiplyByFactor()
    {
        var money = new Money(100, "BRL");

        var result = money.Multiply(2.5m);

        Assert.Equal(250, result.Amount);
    }

    [Fact]
    public void Divide_ShouldDivideByDivisor()
    {
        var money = new Money(100, "BRL");

        var result = money.Divide(4);

        Assert.Equal(25, result.Amount);
    }

    [Fact]
    public void Operators_ShouldWorkCorrectly()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(50, "BRL");

        Assert.Equal(150, (money1 + money2).Amount);
        Assert.Equal(50, (money1 - money2).Amount);
        Assert.Equal(200, (money1 * 2).Amount);
        Assert.Equal(50, (money1 / 2).Amount);
    }

    [Fact]
    public void ComparisonOperators_ShouldWorkCorrectly()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(50, "BRL");
        var money3 = new Money(100, "BRL");

        Assert.True(money1 > money2);
        Assert.True(money2 < money1);
        Assert.True(money1 >= money3);
        Assert.True(money1 <= money3);
        Assert.True(money1 == money3);
        Assert.True(money1 != money2);
    }

    [Fact]
    public void Equals_ShouldReturnTrue_WhenAmountAndCurrencyAreSame()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(100, "BRL");

        Assert.True(money1.Equals(money2));
        Assert.Equal(money1, money2);
    }

    [Fact]
    public void Equals_ShouldReturnFalse_WhenCurrenciesDifferent()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(100, "USD");

        Assert.False(money1.Equals(money2));
        Assert.NotEqual(money1, money2);
    }

    [Fact]
    public void CompareTo_ShouldCompareAmounts()
    {
        var money1 = new Money(100, "BRL");
        var money2 = new Money(50, "BRL");
        var money3 = new Money(100, "BRL");

        Assert.True(money1.CompareTo(money2) > 0);
        Assert.True(money2.CompareTo(money1) < 0);
        Assert.True(money1.CompareTo(money3) == 0);
    }

    [Fact]
    public void Zero_ShouldReturnMoneyWithZeroAmount()
    {
        var zero = Money.Zero;

        Assert.Equal(0, zero.Amount);
        Assert.Equal("BRL", zero.Currency);
    }

    [Fact]
    public void ImplicitConversion_ToDecimal_ShouldWork()
    {
        var money = new Money(123.45m, "BRL");

        decimal value = money;

        Assert.Equal(123.45m, value);
    }

    [Fact]
    public void ExplicitConversion_FromDecimal_ShouldWork()
    {
        decimal value = 123.45m;

        var money = (Money)value;

        Assert.Equal(123.45m, money.Amount);
        Assert.Equal("BRL", money.Currency);
    }

    [Theory]
    [InlineData(100.123, 100.12)]
    [InlineData(100.125, 100.13)]
    [InlineData(100.999, 101.00)]
    public void Constructor_ShouldRoundCorrectly(decimal input, decimal expected)
    {
        var money = new Money(input, "BRL");

        Assert.Equal(expected, money.Amount);
    }
}
