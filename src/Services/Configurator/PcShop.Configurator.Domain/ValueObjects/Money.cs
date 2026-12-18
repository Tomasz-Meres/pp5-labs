using System.Text.RegularExpressions;
using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.ValueObjects;

public sealed record Money
{
    private static readonly Regex CurrencyRegex = new("^[A-Z]{3}$", RegexOptions.Compiled);

    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Of(decimal amount, string currency)
    {
        if (amount < 0m || decimal.Round(amount, 2) != amount)
            throw new InvalidMoneyAmountException(amount);

        if (string.IsNullOrWhiteSpace(currency))
            throw new InvalidCurrencyException(currency);

        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (!CurrencyRegex.IsMatch(normalizedCurrency))
            throw new InvalidCurrencyException(currency);

        return new Money(decimal.Round(amount, 2), normalizedCurrency);
    }

    public static Money Zero(string currency = "PLN") => Of(0m, currency);

    public Money Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Currency != other.Currency)
            throw new CurrencyMismatchException(Currency, other.Currency);

        return new Money(Amount + other.Amount, Currency);
    }
}
