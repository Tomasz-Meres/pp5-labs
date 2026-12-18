using PcShop.Configurator.Domain.Entities;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.Rules;

public sealed class SingleKindRule : ICompatibilityRule
{
    private static readonly HashSet<ComponentKind> SingleAllowedKinds =
    [
        ComponentKind.Cpu,
        ComponentKind.Motherboard,
        ComponentKind.PowerSupply,
        ComponentKind.Case,
        ComponentKind.Gpu
    ];

    public void EnsureCanAdd(IReadOnlyCollection<SetComponent> current, SetComponent candidate)
    {
        if (SingleAllowedKinds.Contains(candidate.Kind) &&
            current.Any(c => c.Kind == candidate.Kind))
        {
            throw new ComponentKindAlreadyPresentException(candidate.Kind);
        }
    }
}
