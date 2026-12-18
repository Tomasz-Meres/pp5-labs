namespace PcShop.Configurator.Domain.Exceptions;

public sealed class InvalidMoneyAmountException : DomainException
{
    public decimal AttemptedAmount { get; }

    public InvalidMoneyAmountException(decimal attemptedAmount)
        : base(
            code: "money.invalid_amount",
            message: $"Money amount must be non-negative with at most 2 decimal places, but was {attemptedAmount}.")
    {
        AttemptedAmount = attemptedAmount;
    }
}
