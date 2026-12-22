using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Domain.Entities;

public sealed class SetComponent
{
    public ComponentId ComponentId { get; }
    public string Name { get; }
    public ComponentKind Kind { get; }
    public Money Price { get; }
    public PowerDraw PowerDraw { get; }
    public SocketType? Socket { get; }
    public MemoryType? MemoryType { get; }

    private SetComponent()
    {
        Name = null!;
        Price = null!;
        PowerDraw = null!;
    }

    internal SetComponent(
        ComponentId componentId,
        string name,
        ComponentKind kind,
        Money price,
        PowerDraw powerDraw,
        SocketType? socket = null,
        MemoryType? memoryType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Component name cannot be empty.", nameof(name));

        ArgumentNullException.ThrowIfNull(price);
        ArgumentNullException.ThrowIfNull(powerDraw);

        if (kind is ComponentKind.Cpu or ComponentKind.Motherboard && socket is null)
            throw new ArgumentException($"Component of kind '{kind}' must specify a SocketType.", nameof(socket));

        if (kind is ComponentKind.Motherboard or ComponentKind.Ram && memoryType is null)
            throw new ArgumentException($"Component of kind '{kind}' must specify a MemoryType.", nameof(memoryType));

        ComponentId = componentId;
        Name = name.Trim();
        Kind = kind;
        Price = price;
        PowerDraw = powerDraw;
        Socket = socket;
        MemoryType = memoryType;
    }
}
