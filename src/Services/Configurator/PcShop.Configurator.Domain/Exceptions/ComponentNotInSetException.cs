using PcShop.Configurator.Domain.Identifiers;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class ComponentNotInSetException : DomainException
{
    public ComponentId ComponentId { get; }

    public ComponentNotInSetException(ComponentId componentId)
        : base(
            code: "computer_set.component_not_in_set",
            message: $"Component '{componentId.Value}' is not present in the computer set.")
    {
        ComponentId = componentId;
    }
}
