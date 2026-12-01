namespace WCV.Persistence;

// Tipo propio para inyectar la cadena de conexión: el contenedor de DI
// no puede distinguir un string de otro, pero sí un DbSettings.
public record DbSettings(string ConnectionString);