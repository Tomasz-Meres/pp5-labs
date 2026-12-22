namespace PcShop.Configurator.Infrastructure.Persistence.Seeders;

public interface IConfiguratorDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}