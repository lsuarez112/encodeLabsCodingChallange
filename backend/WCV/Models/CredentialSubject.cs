using System.Text.Json.Serialization;
namespace WCV.Models;

// Propiedades declaradas en orden alfabético del nombre JSON:
// la firma (canonicalización, spec 4.1.2) depende de este orden.
// El uso de [JsonPropertyName] da nombre exacto que solicita la firma
// Todos los campos son required para completar la firma

public class CredentialSubject
{
    [JsonPropertyName("apellido")] public required string Apellido { get; init; }
    [JsonPropertyName("categoria")] public required string Categoria { get; init; }
    [JsonPropertyName("dni")] public required string Dni { get; init; }
    [JsonPropertyName("foto")] public required string Foto { get; init; }
    [JsonPropertyName("id")] public required string Id { get; init; }
    [JsonPropertyName("nombre")] public required string Nombre { get; init; }
    [JsonPropertyName("numeroSocio")] public required string NumeroSocio { get; init; }
}