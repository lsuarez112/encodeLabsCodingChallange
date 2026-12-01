using Microsoft.Data.Sqlite;

namespace WCV.Persistence;

public static class Schema
{
    private const string Sql = """
        CREATE TABLE IF NOT EXISTS contador_socios (
            id INTEGER PRIMARY KEY CHECK (id = 1),
            ultimo INTEGER NOT NULL
        );

        INSERT OR IGNORE INTO contador_socios (id, ultimo) VALUES (1, 0);

        CREATE TABLE IF NOT EXISTS credentials (
            id TEXT PRIMARY KEY,
            numero_socio INTEGER NOT NULL UNIQUE,
            dni TEXT NOT NULL UNIQUE,
            nombre TEXT NOT NULL,
            apellido TEXT NOT NULL,
            categoria TEXT NOT NULL,
            foto TEXT NOT NULL,
            estado INTEGER NOT NULL,
            valid_from TEXT NOT NULL,
            valid_until TEXT NOT NULL,
            proof_value TEXT NOT NULL,
            credencial_json TEXT NOT NULL
        );
        """;

    public static void Ensure(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = Sql;
        command.ExecuteNonQuery();
    }
}