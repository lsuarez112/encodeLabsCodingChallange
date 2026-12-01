// Convertidor propio para respetar formato de fecha
// La regla exite 2026-08-09T14:32:10Z
// InvariantCulture para replicar resultado en cualquier máquina

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WCV.Serialization;

public class UtcSecondsDateTimeConverter : JsonConverter<DateTimeOffset>
{
    private const string Format = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => DateTimeOffset.Parse(reader.GetString()!, CultureInfo.InvariantCulture,
                                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture));
}