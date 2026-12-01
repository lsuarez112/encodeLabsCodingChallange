using System.Text;
using WCV.Issuer;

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

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
