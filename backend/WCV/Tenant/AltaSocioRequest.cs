using System.ComponentModel.DataAnnotations;
using WCV.Models;

namespace WCV.Tenant;

// Datos que carga el administrador (consigna 4.1.3), validados en la frontera HTTP.
// No incluye id, numeroSocio, fechas ni estado: los genera el sistema.
public record AltaSocioRequest(
    [Required, StringLength(100), RegularExpression(Patrones.Nombre, ErrorMessage = Patrones.NombreError)]
    string Nombre,

    [Required, StringLength(100), RegularExpression(Patrones.Nombre, ErrorMessage = Patrones.NombreError)]
    string Apellido,

    [Required, RegularExpression(Patrones.Dni, ErrorMessage = Patrones.DniError)]
    string Dni,

    [Required, AllowedValues(Categorias.Adulto, Categorias.Juvenil, Categorias.Nino,
        ErrorMessage = "La categoría debe ser adulto, juvenil o niño.")]
    string Categoria,

    [Required, HttpUrl]
    string Foto);

internal static class Patrones
{
    // Letras Unicode (tildes y ñ incluidas) separadas por un espacio, apóstrofo o guion.
    // Excluye emojis y otros caracteres fuera del plano básico (decisión 10).
    public const string Nombre = @"^\p{L}+(?:[ '\-]\p{L}+)*$";
    public const string NombreError = "Solo letras, separadas por espacio, apóstrofo o guion.";

    // DNI canónico: solo dígitos (decisión 9). La UI se encarga de quitar puntos.
    public const string Dni = @"^\d{7,8}$";
    public const string DniError = "El DNI debe tener 7 u 8 dígitos, sin puntos ni espacios.";
}
