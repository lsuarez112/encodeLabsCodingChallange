using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using WCV.Issuer;
using WCV.Models;
using WCV.Persistence;
using WCV.Serialization;

namespace WCV.Tenant;

// Rol Tenant (club-futbol): arma el credentialSubject, pide la firma al Issuer
// y persiste. Todo dentro de una transacción: si algo falla, no queda nada.
public class AltaService(ICredentialIssuer issuer, DbSettings db)
{
    private const int MaxNumeroSocio = 999_999; // numeroSocio de 6 dígitos (decisión 5)

    private const string IncrementarContadorSql =
        "UPDATE contador_socios SET ultimo = ultimo + 1 WHERE id = 1 RETURNING ultimo;";

    private const string InsertarCredencialSql = """
        INSERT INTO credentials (id, numero_socio, dni, nombre, apellido, categoria, foto,
                                 estado, valid_from, valid_until, proof_value, credencial_json)
        VALUES (@Id, @NumeroSocio, @Dni, @Nombre, @Apellido, @Categoria, @Foto,
                @Estado, @ValidFrom, @ValidUntil, @ProofValue, @CredencialJson);
        """;

    private const string ExisteDniSql = "SELECT EXISTS(SELECT 1 FROM credentials WHERE dni = @Dni)";

    // SQLITE_CONSTRAINT_UNIQUE: https://sqlite.org/rescode.html#constraint_unique
    private const int SqliteConstraintUnique = 2067;

    private static readonly JsonSerializerOptions StoredJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async Task<VerifiableCredential> CrearAsync(AltaSocioRequest request, CancellationToken ct)
    {
        await using var connection = new SqliteConnection(db.ConnectionString);
        await connection.OpenAsync(ct);

        // BEGIN IMMEDIATE: toma el candado de escritura acá (decisión 13)
        using var transaction = connection.BeginTransaction();

        // Seguro sin condición de carrera: BEGIN IMMEDIATE ya tiene el candado de escritura.
        // Evita firmar una credencial que el INSERT rechazaría.
        var existe = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            ExisteDniSql,
            new { request.Dni }, transaction, cancellationToken: ct));
        if (existe)
            throw new DniDuplicadoException();

        var numero = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            IncrementarContadorSql, transaction: transaction, cancellationToken: ct));

        if (numero > MaxNumeroSocio)
            throw new InvalidOperationException($"Se superó el máximo de {MaxNumeroSocio} socios.");

        var subject = new CredentialSubject
        {
            Apellido = request.Apellido,
            Categoria = request.Categoria,
            Dni = request.Dni,
            Foto = request.Foto,
            Id = $"did:example:{Guid.NewGuid()}",
            Nombre = request.Nombre,
            NumeroSocio = numero.ToString("D6", CultureInfo.InvariantCulture)
        };

        // Si la firma falla, la excepción sale de acá sin pasar por Commit → rollback
        var credential = issuer.Issue(subject);

        try
        {
            await connection.ExecuteAsync(new CommandDefinition(InsertarCredencialSql, new
            {
                credential.Id,
                NumeroSocio = numero,
                subject.Dni,
                subject.Nombre,
                subject.Apellido,
                subject.Categoria,
                subject.Foto,
                Estado = (int)credential.CredentialStatus,
                ValidFrom = FormatearFecha(credential.ValidFrom),
                ValidUntil = FormatearFecha(credential.ValidUntil),
                credential.Proof.ProofValue,
                CredencialJson = JsonSerializer.Serialize(credential, StoredJsonOptions)
            }, transaction, cancellationToken: ct));
        }
        catch (SqliteException ex) when (EsDniDuplicado(ex))
        {
            throw new DniDuplicadoException(ex);
        }

        transaction.Commit();
        return credential;
    }

    private static string FormatearFecha(DateTimeOffset value)
        => value.UtcDateTime.ToString(UtcSecondsDateTimeConverter.Format, CultureInfo.InvariantCulture);

    private static bool EsDniDuplicado(SqliteException ex)
        => ex.SqliteExtendedErrorCode == SqliteConstraintUnique
           && ex.Message.Contains("credentials.dni", StringComparison.Ordinal);
}