using System.Text;
using System.Security.Cryptography;

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using WCV.Issuer;
using WCV.Models;
using WCV.Serialization;

namespace WCV.Tests.Issuer;

public class HmacCredentialIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 9, 14, 32, 10, TimeSpan.Zero);

    private static readonly IssuerOptions TestOptions = new()
    {
        Did = "did:example:futbol",
        KeyId = "did:example:futbol#key-1",
        BaseUrl = "https://credenciales.futbol.com.ar",
        SecretKey = "clave-de-prueba-solo-para-tests-0123456789"
    };

    private static HmacCredentialIssuer CreateIssuer() =>
        new(Options.Create(TestOptions), new FakeTimeProvider(Now));

    private static CredentialSubject Subject() => new()
    {
        Apellido = "Pérez",
        Categoria = Categorias.Adulto,
        Dni = "30123456",
        Foto = "https://cdn.futbol.com.ar/socios/8f14e45f.jpg",
        Id = "did:example:3fa85f64-5717-4562-b3fc-2c963f66afa6",
        Nombre = "Juan",
        NumeroSocio = "000123"
    };

    [Fact]
    public void Issue_SetsValidUntilOneYearAfterValidFrom()
    {
        var vc = CreateIssuer().Issue(Subject());

        Assert.Equal(Now, vc.ValidFrom);
        Assert.Equal(Now.AddYears(1), vc.ValidUntil);
    }

    [Fact]
    public void Issue_SetsProofCreatedToIssuanceTime()
    {
        var vc = CreateIssuer().Issue(Subject());

        Assert.Equal(Now, vc.Proof.Created);
    }

    [Fact]
    public void Issue_BuildsIdFromBaseUrlAndNewGuid()
    {
        var vc = CreateIssuer().Issue(Subject());

        var prefix = TestOptions.BaseUrl + "/";

        Assert.StartsWith(prefix, vc.Id);
        Assert.True(Guid.TryParseExact(vc.Id[prefix.Length..], "D", out _));
    }

    [Fact]
    public void Issue_GeneratesDifferentIdForEachCredential()
    {
        var issuer = CreateIssuer();

        var first = issuer.Issue(Subject());
        var second = issuer.Issue(Subject());

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Issue_UsesFixedTypeAndConfiguredIdentifiers()
    {
        var vc = CreateIssuer().Issue(Subject());

        Assert.Equal(new[] { "VerifiableCredential", "SocioCredential" }, vc.Type);
        Assert.Equal(TestOptions.Did, vc.Issuer);
        Assert.Equal(TestOptions.KeyId, vc.Proof.VerificationMethod);
    }

    [Fact]
    public void Issue_DefaultsStatusToActiveAndKeepsSubject()
    {
        var subject = Subject();

        var vc = CreateIssuer().Issue(subject);

        Assert.Equal(CredentialStatus.Active, vc.CredentialStatus);
        Assert.Same(subject, vc.CredentialSubject);
    }

    [Fact]
    public void Issue_UsesTheGivenStatus()
    {
        var vc = CreateIssuer().Issue(Subject(), CredentialStatus.Suspended);

        Assert.Equal(CredentialStatus.Suspended, vc.CredentialStatus);
    }

    [Fact]
    public void Issue_ProofValueIsHmacSha256OfCanonicalJsonWithoutProof()
    {
        var vc = CreateIssuer().Issue(Subject());

        var canonical = CanonicalJson.Serialize(vc);
        var key = Encoding.UTF8.GetBytes(TestOptions.SecretKey);
        var expected = Convert.ToBase64String(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(canonical)));

        Assert.Equal(expected, vc.Proof.ProofValue);
    }
}