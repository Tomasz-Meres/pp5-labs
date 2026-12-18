namespace PcShop.Configurator.Domain.Exceptions;

public sealed class InvalidPowerDrawException : DomainException
{
    public int AttemptedValue { get; }

    public InvalidPowerDrawException(int attemptedValue, string message)
        : base(code: "power_draw.invalid", message: message)
    {
        AttemptedValue = attemptedValue;
    }
}
