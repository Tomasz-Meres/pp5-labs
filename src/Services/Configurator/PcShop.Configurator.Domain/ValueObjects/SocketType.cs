using System.Text.RegularExpressions;
using PcShop.Configurator.Domain.Exceptions;

namespace PcShop.Configurator.Domain.ValueObjects;

public sealed record SocketType
{
    private static readonly Regex SocketRegex = new("^[A-Z0-9]{3,12}$", RegexOptions.Compiled);

    public string Value { get; }

    private SocketType(string value)
    {
        Value = value;
    }

    public static SocketType Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidSocketTypeException(raw);

        var normalized = raw
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .ToUpperInvariant();

        if (!SocketRegex.IsMatch(normalized))
            throw new InvalidSocketTypeException(raw);

        return new SocketType(normalized);
    }

    public bool IsCompatibleWith(SocketType other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Value == other.Value;
    }
}
