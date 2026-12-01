// Categoría de membresía del socio dentro del club

namespace WCV.Models;

public static class Categorias
{
    public const string Adulto = "adulto";
    public const string Juvenil = "juvenil";
    public const string Nino = "niño";

    public static readonly string[] Todas = [Adulto, Juvenil, Nino];
}