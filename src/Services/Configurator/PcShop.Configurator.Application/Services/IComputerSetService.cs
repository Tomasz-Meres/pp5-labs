using PcShop.Configurator.Application.DTOs;

namespace PcShop.Configurator.Application.Services;

public interface IComputerSetService
{
    Task<ComputerSetDto> StartConfigurationAsync(
        Guid customerId,
        string currency = "PLN",
        CancellationToken cancellationToken = default);

    Task<ComputerSetDto?> GetComputerSetAsync(
        Guid computerSetId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ComputerSetDto>> GetComputerSetsByCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    Task<ComputerSetDto> AddComponentAsync(
        Guid computerSetId,
        AddComponentCommand command,
        CancellationToken cancellationToken = default);

    Task<ComputerSetDto> RemoveComponentAsync(
        Guid computerSetId,
        Guid componentId,
        CancellationToken cancellationToken = default);

    Task<ComputerSetDto> ValidateSetAsync(
        Guid computerSetId,
        int powerHeadroomPercent = 20,
        CancellationToken cancellationToken = default);

    Task DeleteComputerSetAsync(
        Guid computerSetId,
        CancellationToken cancellationToken = default);
}