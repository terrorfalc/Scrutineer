using System.Numerics;
using System.Runtime.CompilerServices;

namespace Scrutineer.Domain;

internal static class Guard
{
    public static T Positive<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : INumber<T>
        => value > T.Zero ? value : throw new ArgumentOutOfRangeException(name, value, "Must be greater than zero.");

    public static T? PositiveWhenSet<T>(T? value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct, INumber<T>
        => value is { } v ? Positive(v, name) : value;

    public static IReadOnlyDictionary<TKey, decimal> AllPositive<TKey>(
        IReadOnlyDictionary<TKey, decimal> values, [CallerArgumentExpression(nameof(values))] string? name = null)
        where TKey : notnull
    {
        foreach (var value in values.Values)
            Positive(value, name);
        return values;
    }
}
