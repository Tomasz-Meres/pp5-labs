using Microsoft.EntityFrameworkCore;
using PcShop.Configurator.Domain.Aggregates;

namespace PcShop.Configurator.Infrastructure.Persistence;

internal sealed class ConfiguratorDbContext : DbContext
{
    public ConfiguratorDbContext(DbContextOptions<ConfiguratorDbContext> options)
        : base(options)
    {
    }

    // Kolekcja wyłącznie dla korzenia agregatu (docelowo tabela configurator.ComputerSets)
    public DbSet<ComputerSet> ComputerSets => Set<ComputerSet>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Automatyczne wczytanie wszystkich klas IEntityTypeConfiguration<T> z projektu Infrastructure
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConfiguratorDbContext).Assembly);
    }
}