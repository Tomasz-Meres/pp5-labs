using PcShop.Configurator.Domain.Enums;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class ComponentKindAlreadyPresentException : DomainException
{
    public ComponentKind Kind { get; }

    public ComponentKindAlreadyPresentException(ComponentKind kind)
        : base(
            code: "computer_set.component_kind_already_present",
            message: $"Computer set already contains a component of kind '{kind}'.")
    {
        Kind = kind;
    }
}
