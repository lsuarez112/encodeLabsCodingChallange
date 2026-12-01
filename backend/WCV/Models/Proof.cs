using System.Text.Json.Serialization;
using WCV.Serialization;
namespace WCV.Models;

public class Proof
{
    [JsonPropertyName("type")] public required string Type { get; init; }
    [JsonPropertyName("created")]
    [JsonConverter(typeof(UtcSecondsDateTimeConverter))]
    public required DateTimeOffset Created { get; init; }
    [JsonPropertyName("verificationMethod")] public required string VerificationMethod { get; init; }
    [JsonPropertyName("proofValue")] public required string ProofValue { get; init; }
}