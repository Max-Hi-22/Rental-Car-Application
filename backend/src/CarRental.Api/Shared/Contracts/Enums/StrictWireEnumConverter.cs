using System.Text.Json;
using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

public sealed class StrictWireEnumConverter<T> : JsonConverter<T> where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected an enum string.");
        try { return WireEnum<T>.Parse(reader.GetString()!); }
        catch (ArgumentException ex) { throw new JsonException(ex.Message, ex); }
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        => writer.WriteStringValue(WireEnum<T>.Format(value));
}
