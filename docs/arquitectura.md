# Arquitectura

## Visión general

```mermaid
flowchart LR
    UI["Frontend React<br/>(alta, listado, resultado)"]

    subgraph API["Backend .NET — un solo proceso"]
        C["CredentialsController<br/>frontera HTTP"]
        subgraph Tenant["Rol Tenant (club-futbol)"]
            A["AltaService"]
            L["ListadoService"]
        end
        subgraph Issuer["Rol Issuer"]
            I["ICredentialIssuer<br/>HmacCredentialIssuer"]
            CJ["CanonicalJson"]
        end
    end

    DB[("SQLite<br/>credentials<br/>contador_socios")]

    UI -- "HTTP / JSON" --> C
    C --> A
    C --> L
    A -- "credentialSubject" --> I
    I -- "VC firmada" --> A
    I --> CJ
    A --> DB
    L --> DB
```

**Separación de roles (consigna, sección 1):**

- **Tenant** (`Tenant/`): arma el `credentialSubject` (DID del socio, número de socio), persiste y lista.
- **Issuer** (`Issuer/`): agrega `id`, `type`, `issuer`, `validFrom`, `validUntil` y `proof`. Es un servicio
  in-process sin endpoint propio, y no conoce la persistencia.
- **El Tenant depende de la interfaz `ICredentialIssuer`, no de la implementación HMAC.** Cambiar el
  mecanismo de firma es cambiar un registro en `Program.cs`, y los tests reemplazan el Issuer por uno
  que falla para verificar el caso 5a.

## Alta de credencial (UC01)

```mermaid
sequenceDiagram
    actor Admin as Administrador
    participant UI as Frontend
    participant C as CredentialsController
    participant A as AltaService
    participant I as Issuer
    participant DB as SQLite

    Admin->>UI: completa el formulario
    UI->>C: POST /api/credentials
    Note over C: validación DataAnnotations<br/>(400 si falla, sin tocar la base)
    C->>A: CrearAsync(request)
    A->>DB: BEGIN IMMEDIATE (toma el candado de escritura)
    A->>DB: ¿existe el DNI?
    alt DNI existente
        A-->>C: DniDuplicadoException (rollback)
        C-->>UI: 409 Conflict
    else DNI nuevo
        A->>DB: UPDATE contador RETURNING ultimo
        A->>A: arma credentialSubject (numeroSocio 6 dígitos)
        A->>I: Issue(subject)
        alt falla la firma (extensión 5a)
            I-->>A: excepción (rollback: contador sin avanzar)
            A-->>C: excepción
            C-->>UI: 500 ProblemDetails (sin detalles internos)
        else firma correcta
            I-->>A: VC firmada (HMAC-SHA256 del JSON canónico)
            A->>DB: INSERT credential (columnas + JSON completo)
            A->>DB: COMMIT
            A-->>C: VC
            C-->>UI: 201 Created + VC
            UI-->>Admin: pantalla de resultado (n.º de socio y vigencia)
        end
    end
```

**Garantía clave:** contador, firma e insert ocurren en **una sola transacción**. Cualquier excepción
anterior al `COMMIT` deshace todo: no se persiste la credencial y el número de socio no queda con huecos.

## Listado (UC02)

`GET /api/credentials` devuelve las credenciales ordenadas de la más nueva a la más antigua.
Se deserializa el JSON guardado, que es la fuente de verdad de la VC firmada; las columnas solo
se usan para ordenar e indexar. Si no hay credenciales devuelve `[]`, y la UI muestra el estado vacío.

## Errores: qué capa traduce qué

| Situación | Dónde se detecta | Traducción | Respuesta |
|---|---|---|---|
| Datos inválidos | `[ApiController]` + atributos de `AltaSocioRequest` | — | `400` con un error por campo |
| DNI duplicado | `AltaService` (SELECT previo; UNIQUE como respaldo) | `DniDuplicadoException` → controller | `409` |
| Falla de firma u otro error | Cualquier capa | Manejador global (`UseExceptionHandler`) | `500` ProblemDetails genérico |

El servicio no conoce HTTP: traduce los errores de infraestructura a excepciones de dominio, y el
controller traduce las excepciones de dominio a códigos HTTP.

## Modelo de datos

```mermaid
erDiagram
    credentials {
        TEXT id PK "id de la VC (URI)"
        INTEGER numero_socio UK
        TEXT dni UK "solo dígitos"
        TEXT nombre
        TEXT apellido
        TEXT categoria
        TEXT foto
        INTEGER estado "0 activa, 1 revocada, 2 suspendida"
        TEXT valid_from "ISO 8601 UTC"
        TEXT valid_until
        TEXT proof_value
        TEXT credencial_json "VC completa, fuente de verdad"
    }
    contador_socios {
        INTEGER id PK "siempre 1"
        INTEGER ultimo "último número asignado"
    }
```

## Firma

1. El Issuer arma la credencial sin `proof` (`UnsignedCredential`).
2. `CanonicalJson` la serializa según la sección 4.1.2: JSON compacto, claves en orden alfabético,
   fechas `yyyy-MM-ddTHH:mm:ssZ` y UTF-8 sin escapar.
3. `proofValue = base64(HMAC-SHA256(json_canónico, clave))`. La clave sale de `Issuer__SecretKey`.

`CanonicalJson` recibe un `UnsignedCredential`, así que `proof` nunca entra en lo que se firma
(verificado por test).

## Estructura del código

```text
backend/WCV/
  Controllers/     CredentialsController (frontera HTTP)
  Tenant/          AltaService, ListadoService, AltaSocioRequest, validaciones, DniDuplicadoException
  Issuer/          ICredentialIssuer, HmacCredentialIssuer, IssuerOptions
  Models/          UnsignedCredential, VerifiableCredential, CredentialSubject, Proof, enums
  Serialization/   CanonicalJson, UtcSecondsDateTimeConverter
  Persistence/     Schema, DbSettings
backend/WCV.Tests/
  Serialization/   JSON canónico contra el ejemplo de la consigna
  Issuer/          campos generados y firma con un vector conocido
  Persistence/     idempotencia del esquema
  Tenant/          transacción, numeración, rollback y duplicados (SQLite real, archivo temporal)
  Api/             punta a punta con WebApplicationFactory (201, 400, 409, 500, listado)
frontend/src/
  api/             contrato y cliente HTTP
  components/      pantallas
```