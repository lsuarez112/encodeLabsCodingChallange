namespace WCV.Tenant;

// Excepción de dominio: el DNI ya tiene una credencial emitida.
// El controller la traduce a 409 Conflict sin necesidad de conocer SQLite.
public sealed class DniDuplicadoException(Exception? innerException = null)
    : Exception("Ya existe una credencial emitida para ese DNI.", innerException);