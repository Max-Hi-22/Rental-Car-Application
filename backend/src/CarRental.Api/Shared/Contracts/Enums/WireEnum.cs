using System.Reflection;
using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

public static class WireEnum<T> where T : struct, Enum
{
    private static readonly IReadOnlyDictionary<T, string> Names = Enum.GetValues<T>()
        .ToDictionary(value => value, value => typeof(T).GetField(value.ToString())!
            .GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
            ?? throw new InvalidOperationException($"Missing wire name: {typeof(T).Name}.{value}"));

    private static readonly IReadOnlyDictionary<string, T> Values = Names
        .ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    public static string Format(T value) => Names.TryGetValue(value, out var name)
        ? name : throw new ArgumentOutOfRangeException(nameof(value));

    public static T Parse(string name) => Values.TryGetValue(name, out var value)
        ? value : throw new ArgumentException($"Invalid {typeof(T).Name} value.", nameof(name));
}
