namespace PcShop.Configurator.Application.DTOs;

public sealed record SetComponentDto(
    Guid ComponentId,
    string Name,
    string Kind,
    decimal PriceAmount,
    string PriceCurrency,
    int PowerDrawWatts,
    string? Socket,
    string? MemoryType);

public sealed record ComputerSetDto(
    Guid ComputerSetId,
    Guid CustomerId,
    string State,
    bool IsValidated,
    decimal TotalPriceAmount,
    string Currency,
    int TotalPowerDrawWatts,
    int? PowerSupplyWatts,
    IReadOnlyList<SetComponentDto> Components);
