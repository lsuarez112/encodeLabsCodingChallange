using System.Text;
using Microsoft.Data.Sqlite;
using WCV.Issuer;
using WCV.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services
    .AddOptions<IssuerOptions>()
    .Bind(builder.Configuration.GetSection(IssuerOptions.SectionName))
    .Validate(o =>
            !string.IsNullOrWhiteSpace(o.Did)
            && !string.IsNullOrWhiteSpace(o.KeyId)
            && !string.IsNullOrWhiteSpace(o.BaseUrl)
            && Encoding.UTF8.GetByteCount(o.SecretKey) >= 32,
        "Configuración del Issuer inválida: faltan valores o la clave tiene menos de 32 bytes.")
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ICredentialIssuer, HmacCredentialIssuer>();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Default.");

// La ruta relativa se ancla al content root (la carpeta de appsettings.json)
// y no al directorio de trabajo, que depende de cómo se lance el proceso.
var csb = new SqliteConnectionStringBuilder(connectionString);
if (!Path.IsPathRooted(csb.DataSource))
{
    csb.DataSource = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
}

builder.Services.AddSingleton(new DbSettings(csb.ToString()));

var app = builder.Build();

var dbSettings = app.Services.GetRequiredService<DbSettings>();
Schema.Ensure(dbSettings.ConnectionString);
app.Logger.LogInformation("Base de datos: {DataSource}",
    new SqliteConnectionStringBuilder(dbSettings.ConnectionString).DataSource);


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
