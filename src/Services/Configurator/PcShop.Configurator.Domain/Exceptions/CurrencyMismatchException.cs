namespace PcShop.Configurator.Domain.Exceptions;

public sealed class CurrencyMismatchException : DomainException
{
    public string ExpectedCurrency { get; }
    public string ActualCurrency { get; }

    public CurrencyMismatchException(string expectedCurrency, string actualCurrency)
        : base(
            code: "money.currency_mismatch",
            message: $"Cannot combine amounts in different currencies: '{expectedCurrency}' and '{actualCurrency}'.")
    {
        ExpectedCurrency = expectedCurrency;
        ActualCurrency = actualCurrency;
    }
}
