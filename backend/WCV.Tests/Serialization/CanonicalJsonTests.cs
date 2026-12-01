using WCV.Models;
using WCV.Serialization;

namespace WCV.Tests.Serialization;

public class CanonicalJsonTests
{
    // JSON canónico de wallet_tech_test.md, sección 4.1.2
    private const string specExample =
        "{\"credentialStatus\":0," +
        "\"credentialSubject\":{\"apellido\":\"Pérez\",\"categoria\":\"adulto\",\"dni\":\"30123456\"," +
        "\"foto\":\"https://cdn.futbol.com.ar/socios/8f14e45f.jpg\"," +
        "\"id\":\"did:example:3fa85f64-5717-4562-b3fc-2c963f66afa6\"," +
        "\"nombre\":\"Juan\",\"numeroSocio\":\"000123\"}," +
        "\"id\":\"https://credenciales.futbol.com.ar/8f14e45f-ceea-467e-9de1-93f5a5f4bfae\"," +
        "\"issuer\":\"did:example:futbol\"," +
        "\"type\":[\"VerifiableCredential\",\"SocioCredential\"]," +
        "\"validFrom\":\"2026-08-09T14:32:10Z\"," +
        "\"validUntil\":\"2027-08-09T14:32:10Z\"}";

    private static UnsignedCredential Sample(string pNombre = "Juan", string pApellido = "Pérez") => new()
    {
        CredentialStatus = CredentialStatus.Active,
        CredentialSubject = new CredentialSubject
        {
            Apellido = pApellido,
            Categoria = Categorias.Adulto,
            Dni = "30123456",
            Foto = "https://cdn.futbol.com.ar/socios/8f14e45f.jpg",
            Id = "did:example:3fa85f64-5717-4562-b3fc-2c963f66afa6",
            Nombre = pNombre,
            NumeroSocio = "000123"
        },
        Id = "https://credenciales.futbol.com.ar/8f14e45f-ceea-467e-9de1-93f5a5f4bfae",
        Issuer = "did:example:futbol",
        Type = ["VerifiableCredential", "SocioCredential"],
        ValidFrom = new DateTimeOffset(2026, 8, 9, 14, 32, 10, TimeSpan.Zero),
        ValidUntil = new DateTimeOffset(2027, 8, 9, 14, 32, 10, TimeSpan.Zero)
    };

    [Fact]
    public void Serialize_ProducesTheCanonicalJsonFromTheStatement()
    {
        var json = CanonicalJson.Serialize(Sample());

        // Quitar en proyecto de mas escala, la impresión en consola
        // puede costar tiempo de computo
        Assert.False(json.Contains("\\u"),
        "Regla 5: los caracteres no ASCII deben ir en UTF-8 literal. ¿Falta el Encoder en CanonicalJson?");
        Assert.False(json.Contains('\n') || json.Contains(' '),
            "Regla 1: el JSON canónico debe ser compacto, sin espacios ni saltos de línea.");

        Assert.Equal(specExample, CanonicalJson.Serialize(Sample()));
    }

    [Fact]
    public void Serialize_WithVerifiableCredential_ExcludesProof()
    {
        var unsigned = Sample();
        var signed = new VerifiableCredential
        {
            CredentialStatus = unsigned.CredentialStatus,
            CredentialSubject = unsigned.CredentialSubject,
            Id = unsigned.Id,
            Issuer = unsigned.Issuer,
            Type = unsigned.Type,
            ValidFrom = unsigned.ValidFrom,
            ValidUntil = unsigned.ValidUntil,
            Proof = new Proof
            {
                Type = "HMAC-SHA256",
                Created = new DateTimeOffset(2026, 8, 9, 14, 32, 10, TimeSpan.Zero),
                VerificationMethod = "did:example:futbol#key-1",
                ProofValue = "b8f3a1e9c02d4f7a6e1b9c3d8f2a5e7b1c4d6f9a0e3b7c1d5f8a2e6b9c0d3f7a"
            }
        };

        // CanonicalJson serializa sin tener en cuenta Proof
        var json = CanonicalJson.Serialize(signed);

        // Quitar en proyecto de mas escala, la impresión en consola
        // puede costar tiempo de computo
        Assert.False(json.Contains("\"proof\""),
                "proof no debe entrar en el JSON que se firma. ¿El parámetro de Serialize dejó de ser UnsignedCredential?");

        Assert.Equal(specExample, json);
        // No es necesario pero explicita el AssertEqual
        Assert.DoesNotContain("\"proof\"", json);
    }

    [Fact]
    public void Serialize_EscapesCharactersOutsideBasicPlane_KnownLimitation()
    {
        var json = CanonicalJson.Serialize(Sample(pNombre: "Ana \U0001F600", pApellido: "Muñoz"));

        Assert.Contains("\\u", json);
    }

    [Fact]
    public void Serialize_DoesNotEscapeNonAsciiCharacters()
    {
        var json = CanonicalJson.Serialize(Sample(pNombre: "Agustín", pApellido: "Muñoz"));

        Assert.DoesNotContain("\\u", json);
    }

}
