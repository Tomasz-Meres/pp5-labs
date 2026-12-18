using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.ValueObjects;

public sealed record PowerDraw
{
    public const int MaxWatts = 3000;

    public int Watts { get; }

    private PowerDraw(int watts)
    {
        Watts = watts;
    }

    public static PowerDraw Zero => new(0);

    public static PowerDraw Of(int watts)
    {
        if (watts < 0 || watts > MaxWatts)
        {
            throw new InvalidPowerDrawException(
                watts,
                $"Power draw must be between 0 and {MaxWatts} W, but was {watts} W.");
        }

        return new PowerDraw(watts);
    }

    public PowerDraw Add(PowerDraw other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Of(Watts + other.Watts);
    }

    public PowerDraw WithHeadroom(int percent)
    {
        if (percent < 0 || percent > 100)
        {
            throw new InvalidPowerDrawException(
                percent,
                $"Power headroom percentage must be between 0 and 100, but was {percent}%.");
        }

        int withHeadroom = (int)Math.Ceiling(Watts * (100m + percent) / 100m);
        return Of(withHeadroom);
    }
}
