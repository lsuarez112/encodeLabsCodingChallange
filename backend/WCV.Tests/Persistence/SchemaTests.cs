using Dapper;
using Microsoft.Data.Sqlite;
using WCV.Persistence;

namespace WCV.Tests.Persistence;

public class SchemaTests : IDisposable
{
    // Un archivo temporal distinto por test: cada test arranca con una base vacía
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"wcv-test-{Guid.NewGuid()}.db");

    private string ConnectionString => $"Data Source={_dbPath}";

    [Fact]
    public void Ensure_CalledTwice_KeepsSingleCounterRowAtZero()
    {
        Schema.Ensure(ConnectionString);
        Schema.Ensure(ConnectionString); // simula un reinicio de la app

        using var connection = new SqliteConnection(ConnectionString);
        var rows = connection
            .Query<(long Id, long Ultimo)>("SELECT id, ultimo FROM contador_socios")
            .ToList();

        var row = Assert.Single(rows);
        Assert.Equal((1L, 0L), row);
    }

    [Fact]
    public void Ensure_CreatesCredentialsTableWithTheNameRequiredBySpec()
    {
        Schema.Ensure(ConnectionString);

        using var connection = new SqliteConnection(ConnectionString);
        var count = connection.ExecuteScalar<long>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'credentials'");

        Assert.Equal(1, count);
    }

    public void Dispose()
    {
        // El pool de conexiones mantiene el archivo abierto: sin esto,
        // Windows no deja borrarlo y se acumulan .db en la carpeta temporal.
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }
}