namespace WCV.Tenant;

// Datos que carga el administrador (consigna 4.1.3).
// No incluye id, numeroSocio, fechas ni estado: los genera el sistema.
public record AltaSocioRequest(
    string Nombre,
    string Apellido,
    string Dni,
    string Categoria,
    string Foto);