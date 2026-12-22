using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PcShop.Configurator.Application.Repositories;
using PcShop.Configurator.Infrastructure.Persistence;
using PcShop.Configurator.Infrastructure.Persistence.Repositories;
using PcShop.Configurator.Infrastructure.Persistence.Seeders;

namespace PcShop.Configurator.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        bool useInMemory = bool.TryParse(
            configuration["Persistence:UseInMemoryDatabase"],
            out bool parsed) && parsed;

        services.AddDbContext<ConfiguratorDbContext>(options =>
        {
            if (useInMemory)
            {
                var dbName = configuration["Persistence:InMemoryDatabaseName"]
                    ?? "PcShopConfiguratorInMemoryDb";
                options.UseInMemoryDatabase(dbName);
            }
            else
            {
                var connectionString = configuration.GetConnectionString("ConfiguratorDb")
                    ?? throw new InvalidOperationException(
                        "Missing connection string 'ConfiguratorDb' in configuration.");

                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "configurator");
                });
            }
        });

        services.AddScoped<IComputerSetRepository, SqlComputerSetRepository>();
        services.AddScoped<IConfiguratorDataSeeder, ConfiguratorDataSeeder>();

        return services;
    }
}