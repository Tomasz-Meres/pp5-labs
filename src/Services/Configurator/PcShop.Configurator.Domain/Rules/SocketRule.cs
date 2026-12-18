using PcShop.Configurator.Domain.Entities;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.Rules;

public sealed class SocketRule : ICompatibilityRule
{
    public void EnsureCanAdd(IReadOnlyCollection<SetComponent> current, SetComponent candidate)
    {
        if (candidate.Kind == ComponentKind.Cpu && candidate.Socket is { } candidateCpuSocket)
        {
            var motherboard = current.FirstOrDefault(c => c.Kind == ComponentKind.Motherboard);
            if (motherboard?.Socket is { } motherboardSocket &&
                !motherboardSocket.IsCompatibleWith(candidateCpuSocket))
            {
                throw new IncompatibleSocketException(motherboardSocket, candidateCpuSocket);
            }
        }

        if (candidate.Kind == ComponentKind.Motherboard && candidate.Socket is { } candidateMbSocket)
        {
            var cpu = current.FirstOrDefault(c => c.Kind == ComponentKind.Cpu);
            if (cpu?.Socket is { } cpuSocket &&
                !cpuSocket.IsCompatibleWith(candidateMbSocket))
            {
                throw new IncompatibleSocketException(cpuSocket, candidateMbSocket);
            }
        }
    }
}
