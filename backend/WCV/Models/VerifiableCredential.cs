using System.Text.Json.Serialization;
namespace WCV.Models;

// Herencia ya que la firma Verificada es la Credencial con la Firma
public class VerifiableCredential : UnsignedCredential
{
    [JsonPropertyName("proof")]
    public required Proof Proof { get; init; }
}