using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class InsufficientPowerSupplyException : DomainException
{
    public PowerDraw RequiredPowerWithHeadroom { get; }
    public PowerDraw ProvidedPower { get; }
    public int HeadroomPercent { get; }

    public InsufficientPowerSupplyException(
        PowerDraw requiredPowerWithHeadroom,
        PowerDraw providedPower,
        int headroomPercent)
        : base(
            code: "computer_set.insufficient_power_supply",
            message: $"Power supply capacity ({providedPower.Watts} W) is below required power with {headroomPercent}% headroom ({requiredPowerWithHeadroom.Watts} W).")
    {
        RequiredPowerWithHeadroom = requiredPowerWithHeadroom;
        ProvidedPower = providedPower;
        HeadroomPercent = headroomPercent;
    }
}
