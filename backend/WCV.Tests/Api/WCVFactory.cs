using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using WCV.Issuer;
using WCV.Persistence;

namespace WCV.Tests.Api;

// Levanta la API real en memoria con una base SQLite temporal propia.
// Entorno "Testing": sin user secrets ni página de errores de desarrollo,
// así los 500 salen como ProblemDetails, igual que en producción.
public sealed class WCVFactory(ICredentialIssuer? issuerOverride = null) : WebApplicationFactory<Program>
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"wcv-it-{Guid.NewGuid()}.db");

    public string ConnectionString => $"Data Source={_dbPath}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(new DbSettings(ConnectionString));
            services.PostConfigure<IssuerOptions>(o =>
                o.SecretKey = "clave-de-prueba-solo-para-tests-0123456789");

            if (issuerOverride is not null)
                services.AddSingleton(issuerOverride);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }
}
