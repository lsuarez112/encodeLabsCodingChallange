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

        transaction.Commit();
        return credential;
    }

    private static string FormatearFecha(DateTimeOffset value)
        => value.UtcDateTime.ToString(UtcSecondsDateTimeConverter.Format, CultureInfo.InvariantCulture);
}