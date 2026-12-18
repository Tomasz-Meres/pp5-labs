using System.Globalization;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Domain.ValueObjects;
using Xunit;

namespace PcShop.Configurator.Domain.Tests;

public class ValueObjectsTests
{
    [Fact]
    public void Money_Add_SameCurrency_ReturnsNewInstanceWithoutMutatingOperands()
    {
        // Arrange
        var first = Money.Of(1299.99m, "pln");
        var second = Money.Of(19.99m, "PLN");

        // Act
        var sum = first.Add(second);

        // Assert
        Assert.Equal(1319.98m, sum.Amount);
        Assert.Equal("PLN", sum.Currency);
        Assert.Equal(1299.99m, first.Amount);
        Assert.Equal(19.99m, second.Amount);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-100")]
    [InlineData("19.999")]
    public void Money_Of_WhenAmountInvalid_ThrowsInvalidMoneyAmountException(string rawAmount)
    {
        // Arrange
        decimal amount = decimal.Parse(rawAmount, CultureInfo.InvariantCulture);

        // Act & Assert
        var ex = Assert.Throws<InvalidMoneyAmountException>(() => Money.Of(amount, "PLN"));
        Assert.Equal("money.invalid_amount", ex.Code);
        Assert.Equal(amount, ex.AttemptedAmount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("zł")]
    [InlineData("PL1")]
    [InlineData("PLNN")]
    public void Money_Of_WhenCurrencyInvalid_ThrowsInvalidCurrencyException(string? currency)
    {
        // Act & Assert
        var ex = Assert.Throws<InvalidCurrencyException>(() => Money.Of(100m, currency!));
        Assert.Equal("money.invalid_currency", ex.Code);
    }

    [Fact]
    public void Money_Add_WhenDifferentCurrencies_ThrowsCurrencyMismatchException()
    {
        // Arrange
        var pln = Money.Of(100m, "PLN");
        var eur = Money.Of(50m, "EUR");

        // Act & Assert
        var ex = Assert.Throws<CurrencyMismatchException>(() => pln.Add(eur));
        Assert.Equal("PLN", ex.ExpectedCurrency);
        Assert.Equal("EUR", ex.ActualCurrency);
    }

    [Theory]
    [InlineData(520, 20, 624)]
    [InlineData(101, 20, 122)]
    [InlineData(0, 20, 0)]
    public void PowerDraw_WithHeadroom_CalculatesExpectedCeilingWatts(int baseWatts, int headroomPercent, int expectedWatts)
    {
        // Arrange
        var draw = PowerDraw.Of(baseWatts);

        // Act
        var result = draw.WithHeadroom(headroomPercent);

        // Assert
        Assert.Equal(expectedWatts, result.Watts);
        Assert.Equal(baseWatts, draw.Watts);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3001)]
    public void PowerDraw_Of_WhenOutOfRange_ThrowsInvalidPowerDrawException(int invalidWatts)
    {
        // Act & Assert
        var ex = Assert.Throws<InvalidPowerDrawException>(() => PowerDraw.Of(invalidWatts));
        Assert.Equal(invalidWatts, ex.AttemptedValue);
    }

    [Theory]
    [InlineData(" am5 ", "AM5")]
    [InlineData("LGA 1700", "LGA1700")]
    [InlineData("sTR-5", "STR5")]
    public void SocketType_Parse_NormalizesValidInput(string raw, string expected)
    {
        // Act
        var socket = SocketType.Parse(raw);

        // Assert
        Assert.Equal(expected, socket.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("AM 5!")]
    public void SocketType_Parse_WhenInvalid_ThrowsInvalidSocketTypeException(string? raw)
    {
        // Act & Assert
        var ex = Assert.Throws<InvalidSocketTypeException>(() => SocketType.Parse(raw));
        Assert.Equal("socket_type.invalid", ex.Code);
    }

    [Theory]
    [InlineData(" ddr5 ", "DDR5")]
    [InlineData("DDR-4", "DDR4")]
    public void MemoryType_Parse_NormalizesValidInput(string raw, string expected)
    {
        // Act
        var memory = MemoryType.Parse(raw);

        // Assert
        Assert.Equal(expected, memory.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("RAM")]
    [InlineData("DDR")]
    [InlineData("DDR0")]
    public void MemoryType_Parse_WhenInvalid_ThrowsInvalidMemoryTypeException(string? raw)
    {
        // Act & Assert
        var ex = Assert.Throws<InvalidMemoryTypeException>(() => MemoryType.Parse(raw));
        Assert.Equal("memory_type.invalid", ex.Code);
    }
}
