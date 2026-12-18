namespace PcShop.Configurator.Domain.Exceptions;

public sealed class InvalidMemoryTypeException : DomainException
{
    public string? AttemptedValue { get; }

    public InvalidMemoryTypeException(string? attemptedValue)
        : base(
            code: "memory_type.invalid",
            message: $"Memory type '{attemptedValue}' is invalid. Expected format DDR1-DDR9 (e.g. DDR4, DDR5).")
    {
        AttemptedValue = attemptedValue;
    }
}
