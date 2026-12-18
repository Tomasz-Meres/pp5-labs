using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Domain.Exceptions;

public sealed class IncompatibleMemoryTypeException : DomainException
{
    public MemoryType ExistingMemoryType { get; }
    public MemoryType CandidateMemoryType { get; }

    public IncompatibleMemoryTypeException(MemoryType existingMemoryType, MemoryType candidateMemoryType)
        : base(
            code: "computer_set.incompatible_memory_type",
            message: $"Candidate memory type '{candidateMemoryType.Value}' is incompatible with existing memory type '{existingMemoryType.Value}'.")
    {
        ExistingMemoryType = existingMemoryType;
        CandidateMemoryType = candidateMemoryType;
    }
}
