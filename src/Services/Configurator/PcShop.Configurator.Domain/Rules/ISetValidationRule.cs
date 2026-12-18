using PcShop.Configurator.Domain.Entities;

namespace PcShop.Configurator.Domain.Rules;

public interface ISetValidationRule
{
    void EnsureSatisfiedBy(IReadOnlyCollection<SetComponent> components);
}
