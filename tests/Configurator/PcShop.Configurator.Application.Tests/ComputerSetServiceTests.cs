using Moq;
using PcShop.Configurator.Application.DTOs;
using PcShop.Configurator.Application.Repositories;
using PcShop.Configurator.Application.Services;
using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.ValueObjects;
using Xunit;

namespace PcShop.Configurator.Application.Tests;

public class ComputerSetServiceTests
{
    private readonly Mock<IComputerSetRepository> _repositoryMock = new();
    private readonly ComputerSetService _sut;

    public ComputerSetServiceTests()
    {
        _sut = new ComputerSetService(_repositoryMock.Object);
    }

    [Fact]
    public async Task StartConfigurationAsync_WhenValidCustomerId_CreatesAndSavesEmptySet()
    {
        // Arrange
        var customerId = Guid.NewGuid();

        // Act
        var result = await _sut.StartConfigurationAsync(customerId, "PLN");

        // Assert
        Assert.NotEqual(Guid.Empty, result.ComputerSetId);
        Assert.Equal(customerId, result.CustomerId);
        Assert.Equal("Empty", result.State);
        Assert.False(result.IsValidated);
        Assert.Empty(result.Components);

        _repositoryMock.Verify(
            r => r.SaveAsync(It.Is<ComputerSet>(s => s.CustomerId.Value == customerId), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetComputerSetAsync_WhenSetExists_ReturnsMappedDto()
    {
        // Arrange
        var existingSet = ComputerSet.Start(CustomerId.New());
        _repositoryMock
            .Setup(r => r.GetByIdAsync(existingSet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSet);

        // Act
        var result = await _sut.GetComputerSetAsync(existingSet.Id.Value);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(existingSet.Id.Value, result.ComputerSetId);
        Assert.Equal("Empty", result.State);
    }

    [Fact]
    public async Task GetComputerSetAsync_WhenSetDoesNotExist_ReturnsNull()
    {
        // Arrange
        var missingSetId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetByIdAsync(new ComputerSetId(missingSetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComputerSet?)null);

        // Act
        var result = await _sut.GetComputerSetAsync(missingSetId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AddComponentAsync_WhenSetExistsAndComponentValid_UpdatesSetAndCallsSaveAsync()
    {
        // Arrange
        var existingSet = ComputerSet.Start(CustomerId.New());
        _repositoryMock
            .Setup(r => r.GetByIdAsync(existingSet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSet);

        var command = new AddComponentCommand(ComponentId: Guid.NewGuid(), Name: "AMD Ryzen 7 7800X3D", Kind: "Cpu", PriceAmount: 1699.00m, PriceCurrency: "PLN", PowerDrawWatts: 125, Socket: "AM5");

        // Act
        var result = await _sut.AddComponentAsync(existingSet.Id.Value, command);

        // Assert
        Assert.Equal("Incomplete", result.State);
        Assert.Single(result.Components);
        Assert.Equal(1699.00m, result.TotalPriceAmount);
        Assert.Equal(125, result.TotalPowerDrawWatts);

        _repositoryMock.Verify(
            r => r.SaveAsync(existingSet, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AddComponentAsync_WhenSetDoesNotExist_ThrowsComputerSetNotFoundAndNeverSaves()
    {
        // Arrange
        var missingSetId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetByIdAsync(new ComputerSetId(missingSetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComputerSet?)null);

        var command = new AddComponentCommand(ComponentId: Guid.NewGuid(), Name: "AMD Ryzen 7 7800X3D", Kind: "Cpu", PriceAmount: 1699.00m, PriceCurrency: "PLN", PowerDrawWatts: 125, Socket: "AM5");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ComputerSetNotFoundException>(
            () => _sut.AddComponentAsync(missingSetId, command));

        Assert.Equal(missingSetId, ex.ComputerSetId.Value);
        _repositoryMock.Verify(
            r => r.SaveAsync(It.IsAny<ComputerSet>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AddComponentAsync_WhenSocketIncompatible_PropagatesExceptionAndNeverSaves()
    {
        // Arrange
        var existingSet = ComputerSet.Start(CustomerId.New());
        existingSet.AddComponent(ComponentId.New(), "ASUS B650-PLUS", ComponentKind.Motherboard, Money.Of(849m, "PLN"), PowerDraw.Of(60), socket: SocketType.Parse("AM5"), memoryType: MemoryType.Parse("DDR5"));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(existingSet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSet);

        var incompatibleCpu = new AddComponentCommand(ComponentId: Guid.NewGuid(), Name: "Intel Core i5-14600K", Kind: "Cpu", PriceAmount: 1299.00m, PriceCurrency: "PLN", PowerDrawWatts: 125, Socket: "LGA1700");

        // Act & Assert
        await Assert.ThrowsAsync<IncompatibleSocketException>(
            () => _sut.AddComponentAsync(existingSet.Id.Value, incompatibleCpu));

        _repositoryMock.Verify(
            r => r.SaveAsync(It.IsAny<ComputerSet>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemoveComponentAsync_WhenComponentInSet_RemovesComponentAndSaves()
    {
        // Arrange
        var existingSet = ComputerSet.Start(CustomerId.New());
        var cpuId = ComponentId.New();
        existingSet.AddComponent(cpuId, "AMD Ryzen 7 7800X3D", ComponentKind.Cpu, Money.Of(1699m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("AM5"));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(existingSet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSet);

        // Act
        var result = await _sut.RemoveComponentAsync(existingSet.Id.Value, cpuId.Value);

        // Assert
        Assert.Equal("Empty", result.State);
        Assert.Empty(result.Components);
        _repositoryMock.Verify(
            r => r.SaveAsync(existingSet, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ValidateSetAsync_WhenSetReadyAndPowerSufficient_ValidatesAndSavesSet()
    {
        // Arrange
        var existingSet = ComputerSet.Start(CustomerId.New());
        existingSet.AddComponent(ComponentId.New(), "CPU", ComponentKind.Cpu, Money.Of(1000m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("AM5"));
        existingSet.AddComponent(ComponentId.New(), "MB", ComponentKind.Motherboard, Money.Of(800m, "PLN"), PowerDraw.Of(60), socket: SocketType.Parse("AM5"), memoryType: MemoryType.Parse("DDR5"));
        existingSet.AddComponent(ComponentId.New(), "RAM", ComponentKind.Ram, Money.Of(400m, "PLN"), PowerDraw.Of(10), memoryType: MemoryType.Parse("DDR5"));
        existingSet.AddComponent(ComponentId.New(), "SSD", ComponentKind.Storage, Money.Of(350m, "PLN"), PowerDraw.Of(5));
        existingSet.AddComponent(ComponentId.New(), "Case", ComponentKind.Case, Money.Of(300m, "PLN"), PowerDraw.Of(0));
        existingSet.AddComponent(ComponentId.New(), "PSU", ComponentKind.PowerSupply, Money.Of(400m, "PLN"), PowerDraw.Of(550));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(existingSet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSet);

        // Act
        var result = await _sut.ValidateSetAsync(existingSet.Id.Value);

        // Assert
        Assert.Equal("Validated", result.State);
        Assert.True(result.IsValidated);
        _repositoryMock.Verify(
            r => r.SaveAsync(existingSet, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ValidateSetAsync_WhenSetIncomplete_ThrowsIncompleteComputerSetExceptionAndNeverSaves()
    {
        // Arrange
        var existingSet = ComputerSet.Start(CustomerId.New());
        _repositoryMock
            .Setup(r => r.GetByIdAsync(existingSet.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSet);

        // Act & Assert
        await Assert.ThrowsAsync<IncompleteComputerSetException>(
            () => _sut.ValidateSetAsync(existingSet.Id.Value));

        _repositoryMock.Verify(
            r => r.SaveAsync(It.IsAny<ComputerSet>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
