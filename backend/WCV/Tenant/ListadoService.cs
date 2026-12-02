using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using WCV.Models;
using WCV.Persistence;

namespace WCV.Tenant;

// UC02: recupera las credenciales emitidas. Se lee el JSON guardado, que es la
// fuente de verdad de la VC firmada (decisión 7); las columnas solo ordenan.
public class ListadoService(DbSettings db)
{
    private const string ListarSql =
        "SELECT credencial_json FROM credentials ORDER BY numero_socio DESC;";

    public async Task<IReadOnlyList<VerifiableCredential>> ListarAsync(CancellationToken ct)
    {
        await using var connection = new SqliteConnection(db.ConnectionString);

        var rows = await connection.QueryAsync<string>(
            new CommandDefinition(ListarSql, cancellationToken: ct));

        return rows
            .Select(json => JsonSerializer.Deserialize<VerifiableCredential>(json)
                ?? throw new InvalidOperationException("Credencial almacenada vacía."))
            .ToList();
    }
}
