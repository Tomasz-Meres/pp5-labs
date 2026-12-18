using PcShop.Configurator.Domain.Identifiers;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class ComputerSetNotFoundException : DomainException
{
    public ComputerSetId ComputerSetId { get; }

    public ComputerSetNotFoundException(ComputerSetId computerSetId)
        : base(
            code: "computer_set.not_found",
            message: $"Computer set with ID '{computerSetId.Value}' was not found.")
    {
        ComputerSetId = computerSetId;
    }
}
