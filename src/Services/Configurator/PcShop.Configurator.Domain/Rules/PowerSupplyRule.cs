using PcShop.Configurator.Domain.Entities;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Domain.Rules;

public sealed class PowerSupplyRule : ISetValidationRule
{
    public const int DefaultHeadroomPercent = 20;

    public int HeadroomPercent { get; }

    public PowerSupplyRule(int headroomPercent = DefaultHeadroomPercent)
    {
        if (headroomPercent < 0 || headroomPercent > 100)
        {
            throw new InvalidPowerDrawException(
                headroomPercent,
                $"Power supply headroom percentage must be between 0 and 100, but was {headroomPercent}%.");
        }

        HeadroomPercent = headroomPercent;
    }

    public void EnsureSatisfiedBy(IReadOnlyCollection<SetComponent> components)
    {
        var powerSupply = components.FirstOrDefault(c => c.Kind == ComponentKind.PowerSupply);
        if (powerSupply is null)
            throw new IncompleteComputerSetException([ComponentKind.PowerSupply]);

        var consumedPower = components
            .Where(c => c.Kind != ComponentKind.PowerSupply)
            .Aggregate(PowerDraw.Zero, (total, component) => total.Add(component.PowerDraw));

        var requiredWithHeadroom = consumedPower.WithHeadroom(HeadroomPercent);

        if (powerSupply.PowerDraw.Watts < requiredWithHeadroom.Watts)
        {
            throw new InsufficientPowerSupplyException(
                requiredWithHeadroom,
                powerSupply.PowerDraw,
                HeadroomPercent);
        }
    }
}
