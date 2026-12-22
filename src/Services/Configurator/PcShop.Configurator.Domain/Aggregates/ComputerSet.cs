using PcShop.Configurator.Domain.Entities;
using PcShop.Configurator.Domain.Enums;
using PcShop.Configurator.Domain.Exceptions;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.Rules;
using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Domain.Aggregates;

public sealed class ComputerSet
{
    private static readonly ComponentKind[] RequiredComponentKinds =
    [
        ComponentKind.Cpu,
        ComponentKind.Motherboard,
        ComponentKind.Ram,
        ComponentKind.Storage,
        ComponentKind.PowerSupply,
        ComponentKind.Case
    ];

    private static readonly ICompatibilityRule[] DefaultCompatibilityRules =
    [
        new SingleKindRule(),
        new SocketRule(),
        new MemoryTypeRule()
    ];

    private static readonly ISetValidationRule[] DefaultValidationRules =
    [
        new PowerSupplyRule(PowerSupplyRule.DefaultHeadroomPercent)
    ];

    private readonly List<SetComponent> _components = new();

    public ComputerSetId Id { get; }
    public CustomerId CustomerId { get; }
    public string Currency { get; }
    public ComputerSetState State { get; private set; }
    public IReadOnlyCollection<SetComponent> Components => _components.AsReadOnly();

    public Money TotalPrice => _components
        .Aggregate(Money.Zero(Currency), (total, component) => total.Add(component.Price));

    public PowerDraw TotalPowerDraw => _components
        .Where(c => c.Kind != ComponentKind.PowerSupply)
        .Aggregate(PowerDraw.Zero, (total, component) => total.Add(component.PowerDraw));

    public PowerDraw? PowerSupplyCapacity => _components
        .FirstOrDefault(c => c.Kind == ComponentKind.PowerSupply)
        ?.PowerDraw;

    private ComputerSet()
    {
        Currency = null!;
    }

    private ComputerSet(ComputerSetId id, CustomerId customerId, string currency)
    {
        Id = id;
        CustomerId = customerId;
        Currency = currency;
        State = ComputerSetState.Empty;
    }

    public static ComputerSet Start(CustomerId customerId, string currency = "PLN")
    {
        var validatedZero = Money.Zero(currency);
        return new ComputerSet(ComputerSetId.New(), customerId, validatedZero.Currency);
    }

    public void AddComponent(
        ComponentId componentId,
        string name,
        ComponentKind kind,
        Money price,
        PowerDraw powerDraw,
        SocketType? socket = null,
        MemoryType? memoryType = null,
        IEnumerable<ICompatibilityRule>? rules = null)
    {
        ArgumentNullException.ThrowIfNull(price);

        if (price.Currency != Currency)
            throw new CurrencyMismatchException(Currency, price.Currency);

        var candidate = new SetComponent(
            componentId,
            name,
            kind,
            price,
            powerDraw,
            socket,
            memoryType);

        var activeRules = rules ?? DefaultCompatibilityRules;
        var currentReadOnly = _components.AsReadOnly();

        foreach (var rule in activeRules)
        {
            rule.EnsureCanAdd(currentReadOnly, candidate);
        }

        _components.Add(candidate);
        RecalculateStateAfterMutation();
    }

    public void RemoveComponent(ComponentId componentId)
    {
        int index = _components.FindIndex(c => c.ComponentId == componentId);
        if (index < 0)
            throw new ComponentNotInSetException(componentId);

        _components.RemoveAt(index);
        RecalculateStateAfterMutation();
    }

    public void Validate(IEnumerable<ISetValidationRule>? rules = null)
    {
        if (State == ComputerSetState.Validated)
            return;

        var missingKinds = GetMissingRequiredKinds();
        if (missingKinds.Count > 0)
            throw new IncompleteComputerSetException(missingKinds);

        var activeRules = rules ?? DefaultValidationRules;
        var currentReadOnly = _components.AsReadOnly();

        foreach (var rule in activeRules)
        {
            rule.EnsureSatisfiedBy(currentReadOnly);
        }

        State = ComputerSetState.Validated;
    }

    public void EnsureOrderable()
    {
        if (State != ComputerSetState.Validated)
            throw new ComputerSetNotValidatedException(Id, State);
    }

    private IReadOnlyCollection<ComponentKind> GetMissingRequiredKinds() =>
        RequiredComponentKinds
            .Where(requiredKind => _components.All(c => c.Kind != requiredKind))
            .ToArray();

    private void RecalculateStateAfterMutation()
    {
        if (_components.Count == 0)
        {
            State = ComputerSetState.Empty;
            return;
        }

        State = GetMissingRequiredKinds().Count == 0
            ? ComputerSetState.ReadyForValidation
            : ComputerSetState.Incomplete;
    }
}
