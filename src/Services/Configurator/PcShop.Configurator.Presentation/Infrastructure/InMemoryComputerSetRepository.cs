using System.Collections.Concurrent;
using PcShop.Configurator.Application.Repositories;
using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Identifiers;

namespace PcShop.Configurator.Presentation.Infrastructure;

public sealed class InMemoryComputerSetRepository : IComputerSetRepository
{
    private readonly ConcurrentDictionary<ComputerSetId, ComputerSet> _storage = new();

    public Task<ComputerSet?> GetByIdAsync(ComputerSetId computerSetId, CancellationToken cancellationToken = default)
    {
        _storage.TryGetValue(computerSetId, out var computerSet);
        return Task.FromResult(computerSet);
    }

    public Task SaveAsync(ComputerSet computerSet, CancellationToken cancellationToken = default)
    {
        _storage[computerSet.Id] = computerSet;
        return Task.CompletedTask;
    }
}
