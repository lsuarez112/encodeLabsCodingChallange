using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using WCV.Issuer;
using WCV.Models;
using WCV.Persistence;
using WCV.Tenant;

namespace WCV.Tests.Tenant;

public class AltaServiceTests : IDisposable
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"wcv-test-{Guid.NewGuid()}.db");

    private string ConnectionString => $"Data Source={_dbPath}";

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

    public AltaServiceTests()
    {
        // Constructor = setup: se ejecuta antes de CADA test
        Schema.Ensure(ConnectionString);
    }

    private static AltaSocioRequest Request(string dni = "30123456") => new(
        Nombre: "Juan",
        Apellido: "Pérez",
        Dni: dni,
        Categoria: Categorias.Adulto,
        Foto: "https://cdn.futbol.com.ar/socios/juan.jpg");

    [Fact]
    public async Task CrearAsync_WhenIssuerFails_PersistsNothingAndDoesNotAdvanceCounter()
    {
        // Arrange
        var service = new AltaService(new FailingIssuer(), new DbSettings(ConnectionString));
        var request = Request();

        // Act + Assert: la excepción del Issuer se propaga
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CrearAsync(request, CancellationToken.None));

        // Assert: nada quedó persistido (UC01, extensión 5a)
        using var connection = new SqliteConnection(ConnectionString);
        Assert.Equal(0, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM credentials"));
        Assert.Equal(0, connection.ExecuteScalar<long>("SELECT ultimo FROM contador_socios"));
    }

    [Fact]
    public async Task CrearAsync_FirstAlta_AssignsNumero000001AndPersistsSignedCredential()
    {
        // Arrange & Act
        var service = new AltaService(CreateIssuer(), new DbSettings(ConnectionString));
        var credential = await service.CrearAsync(Request(), CancellationToken.None);

        // Assert
        Assert.Equal("000001", credential.CredentialSubject.NumeroSocio);

        using var connection = new SqliteConnection(ConnectionString);
        Assert.Equal(1, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM credentials"));
        Assert.Equal(1, connection.ExecuteScalar<long>("SELECT ultimo FROM contador_socios"));

        var storedJson = connection.ExecuteScalar<string>("SELECT credencial_json FROM credentials");
        Assert.Contains("\"proof\"", storedJson);
    }

    [Fact]
    public async Task CrearAsync_TwoAltasAcrossInstances_AssignsSequentialNumeroSocio()
    {
        // Arrange & Act
        var first = await new AltaService(CreateIssuer(), new DbSettings(ConnectionString))
        .CrearAsync(Request(), CancellationToken.None);

        var second = await new AltaService(CreateIssuer(), new DbSettings(ConnectionString))
        .CrearAsync(Request(dni: "30123457"), CancellationToken.None);

        // Assert
        Assert.Equal("000001", first.CredentialSubject.NumeroSocio);
        Assert.Equal("000002", second.CredentialSubject.NumeroSocio);

        using var connection = new SqliteConnection(ConnectionString);
        Assert.Equal(2, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM credentials"));
        Assert.Equal(2, connection.ExecuteScalar<long>("SELECT ultimo FROM contador_socios"));

    }

    [Fact]
    public async Task CrearAsync_DuplicateDni_ThrowsAndDoesNotAdvanceCounter()
    {
        // Arrange
        var service = new AltaService(CreateIssuer(), new DbSettings(ConnectionString));

        // Act
        var first = await service.CrearAsync(Request(), CancellationToken.None);
        // Catch error
        await Assert.ThrowsAsync<DniDuplicadoException>(
                    () => service.CrearAsync(Request(), CancellationToken.None));

        // Assert
        Assert.Equal("000001", first.CredentialSubject.NumeroSocio);
        // Assert.Equal("000002", second.CredentialSubject.NumeroSocio);

        using var connection = new SqliteConnection(ConnectionString);
        Assert.Equal(1, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM credentials"));
        Assert.Equal(1, connection.ExecuteScalar<long>("SELECT ultimo FROM contador_socios"));

    }

    [Fact]
    public async Task CrearAsync_WhenNumeroSocioCollides_DoesNotReportDuplicateDni()
    {
        // Arrange: una fila con numero_socio = 1 cargada a mano, con OTRO DNI.
        // Simula un contador desfasado: el próximo número (1) ya está usado.
        using (var setup = new SqliteConnection(ConnectionString))
        {
            setup.Execute("""
            INSERT INTO credentials (id, numero_socio, dni, nombre, apellido, categoria, foto,
                                     estado, valid_from, valid_until, proof_value, credencial_json)
            VALUES ('preexistente', 1, '99999999', 'Ana', 'Gómez', 'adulto', 'https://x/y.jpg',
                    0, '2026-01-01T00:00:00Z', '2027-01-01T00:00:00Z', 'x', '{}')
            """);
        }
        var service = new AltaService(CreateIssuer(), new DbSettings(ConnectionString));

        // Act + Assert: sale el error técnico, NO DniDuplicadoException
        await Assert.ThrowsAsync<SqliteException>(
            () => service.CrearAsync(Request(), CancellationToken.None));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }

    private sealed class FailingIssuer : ICredentialIssuer
    {
        public VerifiableCredential Issue(CredentialSubject subject,
                                          CredentialStatus status = CredentialStatus.Active)
            => throw new InvalidOperationException("Firma simulada fallida");
    }
}