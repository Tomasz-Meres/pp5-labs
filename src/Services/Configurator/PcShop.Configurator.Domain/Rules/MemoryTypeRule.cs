using PcShop.Configurator.Domain.Entities;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.Rules;

public sealed class MemoryTypeRule : ICompatibilityRule
{
    public void EnsureCanAdd(IReadOnlyCollection<SetComponent> current, SetComponent candidate)
    {
        if (candidate.Kind == ComponentKind.Ram && candidate.MemoryType is { } candidateRamMemory)
        {
            var motherboard = current.FirstOrDefault(c => c.Kind == ComponentKind.Motherboard);
            if (motherboard?.MemoryType is { } motherboardMemory &&
                !motherboardMemory.IsCompatibleWith(candidateRamMemory))
            {
                throw new IncompatibleMemoryTypeException(motherboardMemory, candidateRamMemory);
            }

            var existingRam = current.FirstOrDefault(c => c.Kind == ComponentKind.Ram);
            if (existingRam?.MemoryType is { } existingRamMemory &&
                !existingRamMemory.IsCompatibleWith(candidateRamMemory))
            {
                throw new IncompatibleMemoryTypeException(existingRamMemory, candidateRamMemory);
            }
        }

        if (candidate.Kind == ComponentKind.Motherboard && candidate.MemoryType is { } candidateMbMemory)
        {
            var existingRam = current.FirstOrDefault(c =>
                c.Kind == ComponentKind.Ram &&
                c.MemoryType is not null &&
                !c.MemoryType.IsCompatibleWith(candidateMbMemory));

            if (existingRam?.MemoryType is { } ramMemory)
            {
                throw new IncompatibleMemoryTypeException(ramMemory, candidateMbMemory);
            }
        }
    }
}
