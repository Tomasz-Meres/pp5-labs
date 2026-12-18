using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.Rules;
using PcShop.Configurator.Domain.ValueObjects;
using Xunit;

namespace PcShop.Configurator.Domain.Tests;

public class ComputerSetTests
{
    [Fact]
    public void AddComponent_WhenEmptyAndAddingCpu_ChangesStateToIncomplete()
    {
        // Arrange (Scenariusz S1)
        var set = ComputerSet.Start(CustomerId.New());

        // Act
        set.AddComponent(ComponentId.New(), "AMD Ryzen 7 7800X3D", ComponentKind.Cpu, Money.Of(1699.00m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("AM5"));

        // Assert
        Assert.Equal(ComputerSetState.Incomplete, set.State);
        Assert.Single(set.Components);
        Assert.Equal(1699.00m, set.TotalPrice.Amount);
        Assert.Equal(125, set.TotalPowerDraw.Watts);
    }

    [Fact]
    public void Validate_WhenReadyForValidationAndSufficientPowerSupply_ChangesStateToValidated()
    {
        // Arrange (Scenariusz S2: 125 + 60 + 10 + 5 + 0 = 200 W; +20% = 240 W <= 550 W)
        var set = CreateCompleteSetReadyForValidation(out _);

        // Act
        set.Validate();

        // Assert
        Assert.Equal(ComputerSetState.Validated, set.State);
        Assert.Equal(200, set.TotalPowerDraw.Watts);
        Assert.Equal(550, set.PowerSupplyCapacity?.Watts);
    }

    [Fact]
    public void AddComponent_WhenValidatedAndAddingGpu_InvalidatesValidationToReadyForValidation()
    {
        // Arrange (Scenariusz S3)
        var set = CreateCompleteSetReadyForValidation(out _);
        set.Validate();

        // Act
        set.AddComponent(ComponentId.New(), "NVIDIA RTX 4080 Super", ComponentKind.Gpu, Money.Of(4599.00m, "PLN"), PowerDraw.Of(320));

        // Assert
        Assert.Equal(ComputerSetState.ReadyForValidation, set.State);
        Assert.Equal(520, set.TotalPowerDraw.Watts);
    }

    [Fact]
    public void RemoveComponent_WhenValidatedAndRemovingMotherboard_InvalidatesValidationToIncomplete()
    {
        // Arrange (Scenariusz S4)
        var set = CreateCompleteSetReadyForValidation(out var motherboardId);
        set.Validate();

        // Act
        set.RemoveComponent(motherboardId);

        // Assert
        Assert.Equal(ComputerSetState.Incomplete, set.State);
        Assert.DoesNotContain(set.Components, c => c.ComponentId == motherboardId);
    }

    [Fact]
    public void RemoveComponent_WhenRemovingLastComponent_ChangesStateToEmpty()
    {
        // Arrange
        var set = ComputerSet.Start(CustomerId.New());
        var cpuId = ComponentId.New();
        set.AddComponent( cpuId, "AMD Ryzen 5 7600", ComponentKind.Cpu, Money.Of(950.00m, "PLN"), PowerDraw.Of(65), socket: SocketType.Parse("AM5"));

        // Act
        set.RemoveComponent(cpuId);

        // Assert
        Assert.Equal(ComputerSetState.Empty, set.State);
        Assert.Empty(set.Components);
    }

    [Fact]
    public void RemoveComponent_WhenMultipleRamSticksPresent_RemovesOnlyOneUnit()
    {
        // Arrange
        var set = ComputerSet.Start(CustomerId.New());
        var ramId = ComponentId.New();
        set.AddComponent(ramId, "DDR5 16GB", ComponentKind.Ram, Money.Of(250m, "PLN"), PowerDraw.Of(5), memoryType: MemoryType.Parse("DDR5"));
        set.AddComponent(ramId, "DDR5 16GB", ComponentKind.Ram, Money.Of(250m, "PLN"), PowerDraw.Of(5), memoryType: MemoryType.Parse("DDR5"));

        // Act
        set.RemoveComponent(ramId);

        // Assert
        Assert.Single(set.Components);
        Assert.Equal(250m, set.TotalPrice.Amount);
    }

    [Fact]
    public void AddComponent_WhenCpuSocketIncompatibleWithMotherboard_ThrowsIncompatibleSocketExceptionAndKeepsState()
    {
        // Arrange (Scenariusz S5 / Niezmiennik I1)
        var set = ComputerSet.Start(CustomerId.New());
        set.AddComponent( ComponentId.New(), "ASUS B650", ComponentKind.Motherboard, Money.Of(850.00m, "PLN"), PowerDraw.Of(60), socket: SocketType.Parse("AM5"), memoryType: MemoryType.Parse("DDR5"));

        // Act & Assert
        var ex = Assert.Throws<IncompatibleSocketException>(() =>
            set.AddComponent(ComponentId.New(), "Intel Core i7-14700K", ComponentKind.Cpu, Money.Of(1800.00m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("LGA1700")));

        Assert.Equal("computer_set.incompatible_socket", ex.Code);
        Assert.Equal("AM5", ex.ExistingSocket.Value);
        Assert.Equal("LGA1700", ex.CandidateSocket.Value);
        Assert.Single(set.Components);
        Assert.Equal(ComputerSetState.Incomplete, set.State);
    }

    [Fact]
    public void AddComponent_WhenRamMemoryTypeIncompatibleWithMotherboard_ThrowsIncompatibleMemoryTypeException()
    {
        // Arrange (Niezmiennik I2)
        var set = ComputerSet.Start(CustomerId.New());
        set.AddComponent(ComponentId.New(), "ASUS B650", ComponentKind.Motherboard, Money.Of(850.00m, "PLN"), PowerDraw.Of(60), socket: SocketType.Parse("AM5"), memoryType: MemoryType.Parse("DDR5"));

        // Act & Assert
        var ex = Assert.Throws<IncompatibleMemoryTypeException>(() =>
            set.AddComponent(ComponentId.New(), "Kingston Fury DDR4 16GB", ComponentKind.Ram, Money.Of(199.00m, "PLN"), PowerDraw.Of(10), memoryType: MemoryType.Parse("DDR4")));

        Assert.Equal("computer_set.incompatible_memory_type", ex.Code);
        Assert.Equal("DDR5", ex.ExistingMemoryType.Value);
        Assert.Equal("DDR4", ex.CandidateMemoryType.Value);
    }

    [Fact]
    public void AddComponent_WhenSingleKindAlreadyPresent_ThrowsComponentKindAlreadyPresentException()
    {
        // Arrange (Niezmiennik I3)
        var set = ComputerSet.Start(CustomerId.New());
        set.AddComponent(ComponentId.New(), "AMD Ryzen 7 7800X3D", ComponentKind.Cpu, Money.Of(1699.00m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("AM5"));

        // Act & Assert
        var ex = Assert.Throws<ComponentKindAlreadyPresentException>(() =>
            set.AddComponent(ComponentId.New(), "AMD Ryzen 9 7950X", ComponentKind.Cpu, Money.Of(2499.00m, "PLN"), PowerDraw.Of(170), socket: SocketType.Parse("AM5")));

        Assert.Equal("computer_set.component_kind_already_present", ex.Code);
        Assert.Equal(ComponentKind.Cpu, ex.Kind);
    }

    [Fact]
    public void Validate_WhenSetIsEmpty_ThrowsIncompleteComputerSetException()
    {
        // Arrange (Scenariusz S6 / Niezmiennik I5)
        var set = ComputerSet.Start(CustomerId.New());

        // Act & Assert
        var ex = Assert.Throws<IncompleteComputerSetException>(() => set.Validate());

        Assert.Equal("computer_set.incomplete", ex.Code);
        Assert.Equal(6, ex.MissingKinds.Count);
        Assert.Equal(ComputerSetState.Empty, set.State);
    }

    [Fact]
    public void Validate_WhenPowerSupplyInsufficientWithHeadroom_ThrowsInsufficientPowerSupplyException()
    {
        // Arrange (Scenariusz S7 / Niezmiennik I6: 520 W + 20% = 624 W > 550 W)
        var set = CreateCompleteSetReadyForValidation(out _);
        set.AddComponent(ComponentId.New(), "NVIDIA RTX 4080 Super", ComponentKind.Gpu, Money.Of(4599.00m, "PLN"), PowerDraw.Of(320));

        // Act & Assert
        var ex = Assert.Throws<InsufficientPowerSupplyException>(() => set.Validate());

        Assert.Equal("computer_set.insufficient_power_supply", ex.Code);
        Assert.Equal(624, ex.RequiredPowerWithHeadroom.Watts);
        Assert.Equal(550, ex.ProvidedPower.Watts);
        Assert.Equal(20, ex.HeadroomPercent);
        Assert.Equal(ComputerSetState.ReadyForValidation, set.State);
    }

    [Fact]
    public void Validate_WithCustomPowerSupplyRuleHeadroom_UsesProvidedStrategyParameter()
    {
        // Arrange: 520 W with 5% headroom = 546 W <= 550 W
        var set = CreateCompleteSetReadyForValidation(out _);
        set.AddComponent(ComponentId.New(), "NVIDIA RTX 4080 Super", ComponentKind.Gpu, Money.Of(4599.00m, "PLN"), PowerDraw.Of(320));

        ISetValidationRule[] customRules = [new PowerSupplyRule(headroomPercent: 5)];

        // Act
        set.Validate(customRules);

        // Assert
        Assert.Equal(ComputerSetState.Validated, set.State);
    }

    [Fact]
    public void RemoveComponent_WhenComponentNotInSet_ThrowsComponentNotInSetException()
    {
        // Arrange (Scenariusz S8 / Niezmiennik I4)
        var set = ComputerSet.Start(CustomerId.New());
        set.AddComponent(ComponentId.New(), "AMD Ryzen 7 7800X3D", ComponentKind.Cpu, Money.Of(1699.00m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("AM5"));

        var missingMotherboardId = ComponentId.New();

        // Act & Assert
        var ex = Assert.Throws<ComponentNotInSetException>(() => set.RemoveComponent(missingMotherboardId));

        Assert.Equal("computer_set.component_not_in_set", ex.Code);
        Assert.Equal(missingMotherboardId, ex.ComponentId);
        Assert.Single(set.Components);
    }

    [Fact]
    public void EnsureOrderable_WhenSetIsNotValidated_ThrowsComputerSetNotValidatedException()
    {
        // Arrange (Niezmiennik I7)
        var set = CreateCompleteSetReadyForValidation(out _);

        // Act & Assert
        var ex = Assert.Throws<ComputerSetNotValidatedException>(() => set.EnsureOrderable());

        Assert.Equal("computer_set.not_validated", ex.Code);
        Assert.Equal(set.Id, ex.ComputerSetId);
        Assert.Equal(ComputerSetState.ReadyForValidation, ex.CurrentState);
    }

    private static ComputerSet CreateCompleteSetReadyForValidation(out ComponentId motherboardId)
    {
        var set = ComputerSet.Start(CustomerId.New());
        motherboardId = ComponentId.New();

        set.AddComponent(ComponentId.New(), "AMD Ryzen 7 7800X3D", ComponentKind.Cpu, Money.Of(1699m, "PLN"), PowerDraw.Of(125), socket: SocketType.Parse("AM5"));
        set.AddComponent(motherboardId, "ASUS B650-PLUS", ComponentKind.Motherboard, Money.Of(849m, "PLN"), PowerDraw.Of(60), socket: SocketType.Parse("AM5"), memoryType: MemoryType.Parse("DDR5"));
        set.AddComponent(ComponentId.New(), "G.SKILL 32GB DDR5", ComponentKind.Ram, Money.Of(499m, "PLN"), PowerDraw.Of(10), memoryType: MemoryType.Parse("DDR5"));
        set.AddComponent(ComponentId.New(), "Samsung 990 Pro 1TB", ComponentKind.Storage, Money.Of(429m, "PLN"), PowerDraw.Of(5));
        set.AddComponent(ComponentId.New(), "Fractal Design North", ComponentKind.Case, Money.Of(599m, "PLN"), PowerDraw.Of(0));
        set.AddComponent(ComponentId.New(), "Seasonic Focus 550W", ComponentKind.PowerSupply, Money.Of(399m, "PLN"), PowerDraw.Of(550));

        return set;
    }
}
