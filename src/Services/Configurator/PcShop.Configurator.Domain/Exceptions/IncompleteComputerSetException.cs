using PcShop.Configurator.Domain.Enums;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class IncompleteComputerSetException : DomainException
{
    public IReadOnlyCollection<ComponentKind> MissingKinds { get; }

    public IncompleteComputerSetException(IReadOnlyCollection<ComponentKind> missingKinds)
        : base(
            code: "computer_set.incomplete",
            message: $"Computer set cannot be validated because required component kinds are missing: {string.Join(", ", missingKinds)}.")
    {
        MissingKinds = missingKinds;
    }
}
