namespace PcShop.Configurator.Domain.Identifiers;

public readonly record struct ComputerSetId
{
    public Guid Value { get; }

    public ComputerSetId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("ComputerSetId cannot be empty.", nameof(value));

        Value = value;
    }

    public static ComputerSetId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
