namespace PcShop.Configurator.Domain.Identifiers;

public readonly record struct ComponentId
{
    public Guid Value { get; }

    public ComponentId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("ComponentId cannot be empty.", nameof(value));

        Value = value;
    }

    public static ComponentId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
