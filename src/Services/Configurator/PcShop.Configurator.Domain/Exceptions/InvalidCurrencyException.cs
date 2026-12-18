namespace PcShop.Configurator.Domain.Exceptions;

public sealed class InvalidCurrencyException : DomainException
{
    public string? AttemptedCurrency { get; }

    public InvalidCurrencyException(string? attemptedCurrency)
        : base(
            code: "money.invalid_currency",
            message: $"Currency must be a 3-letter ISO code (A-Z), but was '{attemptedCurrency}'.")
    {
        AttemptedCurrency = attemptedCurrency;
    }
}
