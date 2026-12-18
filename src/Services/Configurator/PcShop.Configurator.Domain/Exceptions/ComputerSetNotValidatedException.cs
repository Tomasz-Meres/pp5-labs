using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Identifiers;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class ComputerSetNotValidatedException : DomainException
{
    public ComputerSetId ComputerSetId { get; }
    public ComputerSetState CurrentState { get; }

    public ComputerSetNotValidatedException(ComputerSetId computerSetId, ComputerSetState currentState)
        : base(
            code: "computer_set.not_validated",
            message: $"Computer set '{computerSetId.Value}' must be in Validated state before ordering, but current state is '{currentState}'.")
    {
        ComputerSetId = computerSetId;
        CurrentState = currentState;
    }
}
