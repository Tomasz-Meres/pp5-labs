namespace PcShop.Configurator.Application.DTOs;

public sealed record AddComponentCommand(
    Guid ComponentId,
    string Name,
    string Kind,
    decimal PriceAmount,
    string PriceCurrency,
    int PowerDrawWatts,
    string? Socket = null,
    string? MemoryType = null);
