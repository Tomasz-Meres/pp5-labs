using PcShop.Configurator.Domain.Entities;

namespace PcShop.Configurator.Domain.Rules;

public interface ICompatibilityRule
{
    void EnsureCanAdd(IReadOnlyCollection<SetComponent> current, SetComponent candidate);
}
