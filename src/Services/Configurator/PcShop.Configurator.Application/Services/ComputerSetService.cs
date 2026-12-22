using PcShop.Configurator.Application.DTOs;
using PcShop.Configurator.Application.Repositories;
using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.Rules;
using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Application.Services;

public sealed class ComputerSetService : IComputerSetService
{
    private readonly IComputerSetRepository _repository;

    public ComputerSetService(IComputerSetRepository repository)
    {
        _repository = repository;
    }

    public async Task<ComputerSetDto> StartConfigurationAsync(
        Guid customerId,
        string currency = "PLN",
        CancellationToken cancellationToken = default)
    {
        var computerSet = ComputerSet.Start(new CustomerId(customerId), currency);
        await _repository.SaveAsync(computerSet, cancellationToken);
        return MapToDto(computerSet);
    }

    public async Task<ComputerSetDto?> GetComputerSetAsync(
        Guid computerSetId,
        CancellationToken cancellationToken = default)
    {
        var computerSet = await _repository.GetByIdAsync(new ComputerSetId(computerSetId), cancellationToken);
        return computerSet is null ? null : MapToDto(computerSet);
    }

    public async Task<IReadOnlyList<ComputerSetDto>> GetComputerSetsByCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var sets = await _repository.GetByCustomerIdAsync(new CustomerId(customerId), cancellationToken);
        return sets.Select(MapToDto).ToList();
    }

    public async Task<ComputerSetDto> AddComponentAsync(
        Guid computerSetId,
        AddComponentCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var computerSet = await GetExistingSetOrThrowAsync(new ComputerSetId(computerSetId), cancellationToken);

        if (!Enum.TryParse<ComponentKind>(command.Kind, ignoreCase: true, out var kind) ||
            !Enum.IsDefined(kind))
        {
            throw new ArgumentException($"Unknown component kind '{command.Kind}'.", nameof(command));
        }

        var componentId = new ComponentId(command.ComponentId);
        var price = Money.Of(command.PriceAmount, command.PriceCurrency);
        var powerDraw = PowerDraw.Of(command.PowerDrawWatts);
        var socket = command.Socket is null ? null : SocketType.Parse(command.Socket);
        var memoryType = command.MemoryType is null ? null : MemoryType.Parse(command.MemoryType);

        computerSet.AddComponent(componentId, command.Name, kind, price, powerDraw, socket, memoryType);

        await _repository.SaveAsync(computerSet, cancellationToken);
        return MapToDto(computerSet);
    }

    public async Task<ComputerSetDto> RemoveComponentAsync(
        Guid computerSetId,
        Guid componentId,
        CancellationToken cancellationToken = default)
    {
        var computerSet = await GetExistingSetOrThrowAsync(new ComputerSetId(computerSetId), cancellationToken);

        computerSet.RemoveComponent(new ComponentId(componentId));

        await _repository.SaveAsync(computerSet, cancellationToken);
        return MapToDto(computerSet);
    }

    public async Task<ComputerSetDto> ValidateSetAsync(
        Guid computerSetId,
        int powerHeadroomPercent = PowerSupplyRule.DefaultHeadroomPercent,
        CancellationToken cancellationToken = default)
    {
        var computerSet = await GetExistingSetOrThrowAsync(new ComputerSetId(computerSetId), cancellationToken);

        ISetValidationRule[] validationRules = [new PowerSupplyRule(powerHeadroomPercent)];
        computerSet.Validate(validationRules);

        await _repository.SaveAsync(computerSet, cancellationToken);
        return MapToDto(computerSet);
    }
    public async Task DeleteComputerSetAsync(
        Guid computerSetId,
        CancellationToken cancellationToken = default)
    {
        var computerSet = await GetExistingSetOrThrowAsync(new ComputerSetId(computerSetId), cancellationToken);
        await _repository.DeleteAsync(computerSet, cancellationToken);
    }

    private async Task<ComputerSet> GetExistingSetOrThrowAsync(
        ComputerSetId computerSetId,
        CancellationToken cancellationToken)
    {
        var computerSet = await _repository.GetByIdAsync(computerSetId, cancellationToken);
        return computerSet ?? throw new ComputerSetNotFoundException(computerSetId);
    }

    private static ComputerSetDto MapToDto(ComputerSet set) =>
        new(
            ComputerSetId: set.Id.Value,
            CustomerId: set.CustomerId.Value,
            State: set.State.ToString(),
            IsValidated: set.State == ComputerSetState.Validated,
            TotalPriceAmount: set.TotalPrice.Amount,
            Currency: set.Currency,
            TotalPowerDrawWatts: set.TotalPowerDraw.Watts,
            PowerSupplyWatts: set.PowerSupplyCapacity?.Watts,
            Components: set.Components
                .Select(c => new SetComponentDto(
                    ComponentId: c.ComponentId.Value,
                    Name: c.Name,
                    Kind: c.Kind.ToString(),
                    PriceAmount: c.Price.Amount,
                    PriceCurrency: c.Price.Currency,
                    PowerDrawWatts: c.PowerDraw.Watts,
                    Socket: c.Socket?.Value,
                    MemoryType: c.MemoryType?.Value))
                .ToList());
}
