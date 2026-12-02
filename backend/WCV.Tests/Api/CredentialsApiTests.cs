using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using WCV.Issuer;
using WCV.Models;

namespace WCV.Tests.Api;

// Tests de punta a punta sobre HTTP: validación, códigos de estado y persistencia.
public class CredentialsApiTests
{
    private const string Url = "/api/credentials";

    private static object Alta(string dni = "30123456") => new
    {
        nombre = "Juan",
        apellido = "Pérez",
        dni,
        categoria = Categorias.Adulto,
        foto = "https://cdn.futbol.com.ar/socios/juan.jpg"
    };

    [Fact]
    public async Task Post_ValidRequest_Returns201WithSignedCredential()
    {
        using var factory = new WCVFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Alta());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var credential = await response.Content.ReadFromJsonAsync<VerifiableCredential>();
        Assert.NotNull(credential);
        Assert.Equal("000001", credential.CredentialSubject.NumeroSocio);
        Assert.Equal("HMAC-SHA256", credential.Proof.Type);
    }

    [Fact]
    public async Task Post_DuplicateDni_Returns409()
    {
        using var factory = new WCVFactory();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync(Url, Alta());

        var response = await client.PostAsJsonAsync(Url, Alta());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidFields_Returns400WithOneErrorPerField()
    {
        using var factory = new WCVFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, new
        {
            nombre = "Ana \U0001F600",
            apellido = "",
            dni = "30.123.456",
            categoria = "veterano",
            foto = "ftp://cdn.futbol.com.ar/x.jpg"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = body.RootElement.GetProperty("errors");
        foreach (var field in new[] { "Nombre", "Apellido", "Dni", "Categoria", "Foto" })
            Assert.True(errors.TryGetProperty(field, out _), $"Falta el error de validación de {field}.");
    }

    [Fact]
    public async Task Post_WhenSigningFails_Returns500AndPersistsNothing()
    {
        using var factory = new WCVFactory(new FailingIssuer());
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Alta());

        // UC01, extensión 5a: se informa el error y no se persiste nada.
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("Firma simulada fallida", await response.Content.ReadAsStringAsync());

        using var connection = new SqliteConnection(factory.ConnectionString);
        Assert.Equal(0, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM credentials"));
        Assert.Equal(0, connection.ExecuteScalar<long>("SELECT ultimo FROM contador_socios"));
    }

    [Fact]
    public async Task Get_WithoutCredentials_ReturnsEmptyList()
    {
        using var factory = new WCVFactory();
        var client = factory.CreateClient();

        var list = await client.GetFromJsonAsync<List<VerifiableCredential>>(Url);

        Assert.NotNull(list);
        Assert.Empty(list);
    }

    [Fact]
    public async Task Get_AfterTwoAltas_ReturnsBothNewestFirst()
    {
        using var factory = new WCVFactory();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync(Url, Alta("30123456"));
        await client.PostAsJsonAsync(Url, Alta("30123457"));

        var list = await client.GetFromJsonAsync<List<VerifiableCredential>>(Url);

        Assert.NotNull(list);
        Assert.Collection(list,
            c => Assert.Equal("000002", c.CredentialSubject.NumeroSocio),
            c => Assert.Equal("000001", c.CredentialSubject.NumeroSocio));
        Assert.All(list, c => Assert.NotNull(c.Proof));
    }

    private sealed class FailingIssuer : ICredentialIssuer
    {
        public VerifiableCredential Issue(CredentialSubject subject,
                                          CredentialStatus status = CredentialStatus.Active)
            => throw new InvalidOperationException("Firma simulada fallida");
    }
}
