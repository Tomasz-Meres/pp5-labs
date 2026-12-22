using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Infrastructure.Persistence.Seeders;

internal sealed class ConfiguratorDataSeeder : IConfiguratorDataSeeder
{
    // Stałe identyfikatory klienta i komponentów ułatwiają powtarzalne testy w API
    public static readonly CustomerId DemoCustomerId =
        new(Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"));

    private static readonly ComponentId CpuComponentId =
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static readonly ComponentId MotherboardComponentId =
        new(Guid.Parse("22222222-2222-2222-2222-222222222222"));
    private static readonly ComponentId RamComponentId =
        new(Guid.Parse("33333333-3333-3333-3333-333333333333"));
    private static readonly ComponentId StorageComponentId =
        new(Guid.Parse("44444444-4444-4444-4444-444444444444"));
    private static readonly ComponentId PowerSupplyComponentId =
        new(Guid.Parse("55555555-5555-5555-5555-555555555555"));
    private static readonly ComponentId CaseComponentId =
        new(Guid.Parse("66666666-6666-6666-6666-666666666666"));

    private readonly ConfiguratorDbContext _dbContext;
    private readonly ILogger<ConfiguratorDataSeeder> _logger;

    public ConfiguratorDataSeeder(
        ConfiguratorDbContext dbContext,
        ILogger<ConfiguratorDataSeeder> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // 1. Przygotowanie schematu odpowiednio do aktywnego dostawcy bazy danych
        if (_dbContext.Database.IsRelational())
        {
            await _dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        // 2. Gwarancja idempotentności – jeśli w tabeli są już jakiekolwiek zestawy, przerywamy
        if (await _dbContext.ComputerSets.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Database already contains computer sets. Skipping ConfiguratorDataSeeder.");
            return;
        }

        // 3. Budowa obiektów startowych wyłącznie przez metody domenowe (pełna walidacja niezmienników)
        var am5 = SocketType.Parse("AM5");
        var ddr5 = MemoryType.Parse("DDR5");

        // Zestaw #1: kompletny, kompatybilny zestaw z zapasem mocy PSU -> stan Validated
        var validatedSet = ComputerSet.Start(DemoCustomerId, "PLN");
        validatedSet.AddComponent(
            CpuComponentId,
            "AMD Ryzen 5 7600",
            ComponentKind.Cpu,
            Money.Of(899.00m, "PLN"),
            PowerDraw.Of(65),
            socket: am5);
        validatedSet.AddComponent(
            MotherboardComponentId,
            "MSI MAG B650 Tomahawk WiFi",
            ComponentKind.Motherboard,
            Money.Of(849.00m, "PLN"),
            PowerDraw.Of(45),
            socket: am5,
            memoryType: ddr5);
        validatedSet.AddComponent(
            RamComponentId,
            "Kingston Fury Beast 32GB DDR5",
            ComponentKind.Ram,
            Money.Of(429.00m, "PLN"),
            PowerDraw.Of(10),
            memoryType: ddr5);
        validatedSet.AddComponent(
            StorageComponentId,
            "Lexar NM790 1TB NVMe",
            ComponentKind.Storage,
            Money.Of(319.00m, "PLN"),
            PowerDraw.Of(5));
        validatedSet.AddComponent(
            PowerSupplyComponentId,
            "be quiet! Pure Power 12 M 650W",
            ComponentKind.PowerSupply,
            Money.Of(449.00m, "PLN"),
            PowerDraw.Of(650));
        validatedSet.AddComponent(
            CaseComponentId,
            "Endorfy Regnum 400 Air",
            ComponentKind.Case,
            Money.Of(329.00m, "PLN"),
            PowerDraw.Zero);
        validatedSet.Validate();

        // Zestaw #2: niekompletny zestaw (tylko CPU) -> stan Incomplete,
        // gotowy do testowania walidacji (błąd IncompleteComputerSetException) lub dokładania części
        var incompleteSet = ComputerSet.Start(DemoCustomerId, "PLN");
        incompleteSet.AddComponent(
            CpuComponentId,
            "AMD Ryzen 5 7600",
            ComponentKind.Cpu,
            Money.Of(899.00m, "PLN"),
            PowerDraw.Of(65),
            socket: am5);

        // 4. Atomowy zapis obu agregatów w jednej transakcji bazodanowej
        await _dbContext.ComputerSets.AddRangeAsync([validatedSet, incompleteSet], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Seeded 2 initial computer sets. ValidatedSetId: {ValidatedSetId}, IncompleteSetId: {IncompleteSetId}",
            validatedSet.Id.Value,
            incompleteSet.Id.Value);
    }
}