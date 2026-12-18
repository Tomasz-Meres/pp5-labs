namespace PcShop.Configurator.Domain.Exceptions;

public sealed class InvalidSocketTypeException : DomainException
{
    public string? AttemptedValue { get; }

    public InvalidSocketTypeException(string? attemptedValue)
        : base(
            code: "socket_type.invalid",
            message: $"Socket type '{attemptedValue}' is invalid. Expected 3 to 12 alphanumeric characters.")
    {
        AttemptedValue = attemptedValue;
    }
}
