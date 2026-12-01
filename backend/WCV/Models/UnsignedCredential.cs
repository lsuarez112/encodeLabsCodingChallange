using System.Text.Json.Serialization;
using WCV.Serialization;
namespace WCV.Models;

// Orden alfabético obligatorio: es la entrada del HMAC (spec 4.1.2, regla 2).
// Define la estructura de datos de la credencial verificable: 
// cada campo que la compone, su tipo, quién lo genera y la regla que determina su valor.
public class UnsignedCredential
{
    [JsonPropertyName("credentialStatus")] public required CredentialStatus CredentialStatus { get; init; }
    [JsonPropertyName("credentialSubject")] public required CredentialSubject CredentialSubject { get; init; }
    [JsonPropertyName("id")] public required string Id { get; init; }
    [JsonPropertyName("issuer")] public required string Issuer { get; init; }
    [JsonPropertyName("type")] public required string[] Type { get; init; }

    [JsonPropertyName("validFrom")]
    [JsonConverter(typeof(UtcSecondsDateTimeConverter))]
    public required DateTimeOffset ValidFrom { get; init; }

    [JsonPropertyName("validUntil")]
    [JsonConverter(typeof(UtcSecondsDateTimeConverter))]
    public required DateTimeOffset ValidUntil { get; init; }
}