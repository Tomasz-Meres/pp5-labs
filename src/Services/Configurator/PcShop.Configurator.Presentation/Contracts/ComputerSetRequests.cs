namespace PcShop.Configurator.Presentation.Contracts;

public sealed record StartConfigurationRequest(Guid CustomerId, string Currency = "PLN");

public sealed record AddComponentRequest(
    Guid ComponentId,
    string Name,
    string Kind,
    decimal PriceAmount,
    string PriceCurrency,
    int PowerDrawWatts,
    string? Socket = null,
    string? MemoryType = null);

public sealed record ValidateComputerSetRequest(int PowerHeadroomPercent = 20);
