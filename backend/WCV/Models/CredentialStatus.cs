namespace WCV.Models;

// System.Text.Json serializa los enums como número por defecto por
// lo que se cumple la generacion del JSON canónico
public enum CredentialStatus
{
    Active = 0,
    Revoked = 1,
    Suspended = 2
}