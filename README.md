# WCV: Wallet de Credenciales Verificables

Prueba técnica. Sistema que emite y gestiona credenciales digitales verificables
para los socios del Club de Fútbol de Córdoba, firmadas con HMAC-SHA256.
El rol de negocio (Tenant) está separado del rol de emisión (Issuer) a nivel de servicio.

## Requisitos

- .NET SDK 10.0 (`dotnet --version`)
- Node.js 24 y npm (`node --version`)

## Inicio rápido

Desde la raíz del repositorio, en Git Bash (o cualquier shell con `openssl`):

```bash
# 1. Backend (terminal 1)
dotnet user-secrets set "Issuer:SecretKey" "$(openssl rand -base64 32)" --project backend/WCV
dotnet run --project backend/WCV

# 2. Frontend (terminal 2)
cd frontend
npm install
npm run dev
```

Abrir `http://localhost:5173`. La API queda en `http://localhost:5064`.

## Configuración del Issuer

Los valores no secretos están en `backend/WCV/appsettings.json`, sección `Issuer`
(`Did`, `KeyId`, `BaseUrl`).

La clave de firma (`Issuer:SecretKey`) es obligatoria, de al menos 32 bytes, y nunca
se guarda en el repositorio. Sin ella la aplicación no inicia.

Generar una clave:

```bash
openssl rand -base64 32
```

Cargarla con alguna de estas dos opciones:

**Secretos de usuario (desarrollo local)**

```bash
dotnet user-secrets set "Issuer:SecretKey" "<clave>" --project backend/WCV
```

**Variable de entorno**

```bash
# Bash / Git Bash
export Issuer__SecretKey="<clave>"
```

```powershell
# PowerShell
$env:Issuer__SecretKey = "<clave>"
```

El doble guion bajo (`__`) equivale al `:` de la configuración (`Issuer:SecretKey`).

## Ejecutar el backend

```bash
dotnet run --project backend/WCV
```

Pedidos de ejemplo para probar la API sin el frontend: `backend/WCV/WCV.http`
(con la extensión REST Client de VS Code).

Escucha en `http://localhost:5064`.

## Ejecutar el frontend

```bash
cd frontend
npm install
npm run dev
```

Detalles en [frontend/README.md](frontend/README.md).

## Tests

```bash
dotnet test backend
```

## Variables de entorno

| Variable | Obligatoria | Default | Uso |
|---|---|---|---|
| `Issuer__SecretKey` | Sí | — | Clave HMAC de firma (≥ 32 bytes) |
| `Issuer__Did` | No | `did:example:futbol` | DID del emisor |
| `Issuer__KeyId` | No | `did:example:futbol#key-1` | `verificationMethod` del proof |
| `Issuer__BaseUrl` | No | `https://credenciales.futbol.com.ar` | Base del `id` de cada credencial |
| `ConnectionStrings__Default` | No | `Data Source=wcv.db` | Ruta de la base SQLite |
| `Cors__AllowedOrigins` | No | `http://localhost:5173` (solo en Development) | Orígenes de la UI, separados por coma |
| `VITE_API_URL` (frontend) | No | `http://localhost:5064` | URL base de la API |

## Base de datos

- Motor: SQLite (archivo local, no requiere servicio). El esquema se crea solo al iniciar la API.
- Ubicación: `backend/WCV/wcv.db`, junto a `appsettings.json` (las rutas relativas se resuelven
  contra el content root). La ruta efectiva se muestra en el log al iniciar (`Base de datos: ...`).
- Para usar otra ruta: variable de entorno `ConnectionStrings__Default`, se define igual que Issuer__SecretKey.
- Reiniciar desde cero: detener la API y borrar `wcv.db`.
- El archivo no se versiona porque contiene datos personales (DNI, nombre).

## Estructura

```text
backend/WCV         API en .NET
backend/WCV.Tests   tests unitarios y de integración
frontend/           UI en React
docs/               arquitectura.md y decisiones.md
```

## Documentación

- [Arquitectura](docs/arquitectura.md)
- [Decisiones de diseño](docs/decisiones.md)