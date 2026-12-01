using System.Text.Encodings.Web;
using System.Text.Json;
using WCV.Models;

namespace WCV.Serialization;

// Serialización canónica de la credencial: entrada del HMAC (spec 4.1.2).
// Orden de claves: lo da el orden de declaración en los modelos.
// Fechas: las resuelve UtcSecondsDateTimeConverter (atributo en los modelos).
public static class CanonicalJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        // Regla 5: tildes y ñ en UTF-8 literal, sin escapar a \uXXXX.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // Regla 1: JSON compacto (es el default, explícito porque lo exige la spec).
        WriteIndented = false
    };

    public static string Serialize(UnsignedCredential credential)
        => JsonSerializer.Serialize(credential, Options);
}