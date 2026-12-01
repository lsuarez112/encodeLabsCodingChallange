# WCV: Wallet de Credenciales Verificables

Prueba técnica. Sistema que emite y gestiona credenciales digitales verificables
para los socios del Club de Fútbol de Córdoba, firmadas con HMAC-SHA256.
El rol de negocio (Tenant) está separado del rol de emisión (Issuer) a nivel de servicio.

## Requisitos

- .NET SDK 10.0 (`dotnet --version`)
- Node.js 24 (frontend)

## Estructura

```
backend/WCV         API en .NET
backend/WCV.Tests   tests
docs/               arquitectura.md y decisiones.md
```

## Configuración del Issuer

Los valores no secretos están en `backend/WCV/appsettings.json`, sección `Issuer`
(`Did`, `KeyId`, `BaseUrl`).

La clave de firma (`Issuer:SecretKey`) es obligatoria, de al menos 32 bytes, y nunca
se guarda en el repositorio. Sin ella la aplicación no inicia.

Generar una clave:

```
openssl rand -base64 32
```

Cargarla con alguna de estas dos opciones:

**Secretos de usuario (desarrollo local)**

```
dotnet user-secrets set "Issuer:SecretKey" "<clave>" --project backend/WCV
```

**Variable de entorno**

```
Issuer__SecretKey=<clave>
```

## Ejecutar el backend

```
dotnet run --project backend/WCV
```

Escucha en `http://localhost:5064`.

## Tests

```
dotnet test backend
```

## Documentación

- [Arquitectura](docs/arquitectura.md)
- [Decisiones de diseño](docs/decisiones.md)