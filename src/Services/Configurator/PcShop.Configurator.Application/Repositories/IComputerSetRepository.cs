using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Identifiers;

namespace PcShop.Configurator.Application.Repositories;

public interface IComputerSetRepository
{
    Task<ComputerSet?> GetByIdAsync(ComputerSetId computerSetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ComputerSet>> GetByCustomerIdAsync(CustomerId customerId, CancellationToken cancellationToken = default);
    Task SaveAsync(ComputerSet computerSet, CancellationToken cancellationToken = default);
    Task DeleteAsync(ComputerSet computerSet, CancellationToken cancellationToken = default);
}