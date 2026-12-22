using Microsoft.EntityFrameworkCore;
using PcShop.Configurator.Application.Repositories;
using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Identifiers;

namespace PcShop.Configurator.Infrastructure.Persistence.Repositories;

internal sealed class SqlComputerSetRepository : IComputerSetRepository
{
    private readonly ConfiguratorDbContext _dbContext;

    public SqlComputerSetRepository(ConfiguratorDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ComputerSet?> GetByIdAsync(
        ComputerSetId computerSetId,
        CancellationToken cancellationToken = default)
    {
        // Przy konfiguracji OwnsMany kolekcja Components jest dołączana automatycznie,
        // ale jawne .Include(...) dokumentuje ładowanie całego agregatu i chroni przy ewentualnej zmianie na HasMany.
        return await _dbContext.ComputerSets
            .Include(cs => cs.Components)
            .FirstOrDefaultAsync(cs => cs.Id == computerSetId, cancellationToken);
    }

    public async Task<IReadOnlyList<ComputerSet>> GetByCustomerIdAsync(
        CustomerId customerId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ComputerSets
            .AsNoTracking()
            .Include(cs => cs.Components)
            .Where(cs => cs.CustomerId == customerId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(ComputerSet computerSet, CancellationToken cancellationToken = default)
    {
        // Nowy zestaw utworzony przez ComputerSet.Start(...) ma stan Detached -> dodajemy go jako Added (INSERT).
        // Zestaw pobrany wcześniej przez GetByIdAsync w tym samym żądaniu HTTP (ten sam Scoped DbContext)
        // jest już śledzony przez Change Tracker -> SaveChangesAsync() samo wykryje zmiany w polach i _components.
        if (_dbContext.Entry(computerSet).State == EntityState.Detached)
        {
            await _dbContext.ComputerSets.AddAsync(computerSet, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(ComputerSet computerSet, CancellationToken cancellationToken = default)
    {
        _dbContext.ComputerSets.Remove(computerSet);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}