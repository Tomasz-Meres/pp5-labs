namespace PcShop.Configurator.Domain.Identifiers;

public readonly record struct CustomerId
{
    public Guid Value { get; }

    public CustomerId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("CustomerId cannot be empty.", nameof(value));

        Value = value;
    }

    public static CustomerId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
