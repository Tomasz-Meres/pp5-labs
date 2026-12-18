using System.Text.RegularExpressions;
using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.ValueObjects;

public sealed record MemoryType
{
    private static readonly Regex MemoryRegex = new("^DDR[1-9]$", RegexOptions.Compiled);

    public string Value { get; }

    private MemoryType(string value)
    {
        Value = value;
    }

    public static MemoryType Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidMemoryTypeException(raw);

        var normalized = raw
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .ToUpperInvariant();

        if (!MemoryRegex.IsMatch(normalized))
            throw new InvalidMemoryTypeException(raw);

        return new MemoryType(normalized);
    }

    public bool IsCompatibleWith(MemoryType other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Value == other.Value;
    }
}
