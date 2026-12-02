# Decisiones de diseño

## Mapa: del formulario a la VC firmada

Cada tramo indica entre corchetes la decisión que lo explica.

```text
React (formulario) ──JSON──▶ CredentialsController
        valida (DataAnnotations) → 400 si falla                        [15]
                                │ AltaSocioRequest
                                ▼
                           AltaService (Tenant)
   BEGIN IMMEDIATE → ¿DNI existe? → contador+1 → arma CredentialSubject  [4, 5, 9, 13]
        └─ DNI existente → rollback → 409                              [9]
                                │ CredentialSubject
                                ▼
                    HmacCredentialIssuer (Issuer)
   arma UnsignedCredential → CanonicalJson → HMAC → VerifiableCredential [6, 11, 12]
        └─ falla la firma → rollback (contador sin avanzar) → 500      [4]
                                │ VC firmada
                                ▼
                    INSERT en SQLite → COMMIT → 201 + VC                [2, 7, 14]
```

## 1. Versión de .NET
- Decisión: .NET 10 (LTS).
- Contexto: la consigna pide "última versión estable"; .NET 11 está disponible desde el 10-nov-2026 como STS.
- Descartada: .NET 11.
- Razón: Asegurar estabilidad, cero sorpresas y compatibilidad.

## 2. Motor de persistencia: SQLite
- Decisión: SQLite en archivo, sin servicio externo. Nombre de la tabla como credentials, como la nombra la consigna. Columnas en el idioma del dominio. Ubicación de la base se ancla al content root y no a BaseDirectory (que se borra con clean). Absoluta por variable de entorno fuera de desarrollo.
- Razón: Portabilidad y velocidad para implementar, en producción se migra a PostgreSQL/MySQL.
- Limitación aceptada: un único escritor a la vez; no afecta porque las altas ya se serializan por el contador (decisión 4).
- Costo: sin migraciones

## 3. Estructura del proyecto
- Decisión: un solo proyecto con carpetas por responsabilidad.
- Regla: el Issuer es una interfaz que no conoce la persistencia. El Tenant (`AltaService`) depende de
  `ICredentialIssuer`, no de la implementación HMAC; el controller solo habla con los servicios del Tenant.
- Costo: los límites se sostienen por disciplina, no por el compilador.

## 4. Alta atómica y numeroSocio
- Decisión: una transacción abarca incrementar el contador, firmar e insertar. Si algo falla, rollback: no se persiste nada y no hay huecos.
- Descartada: secuencia/autoincremento, que admite huecos al fallar la firma.
- Costo: las altas se serializan (espera hasta el cierre de la operación).

## 5. Formato de numeroSocio
- Decisión: string de 6 dígitos con ceros a la izquierda (ej. "000123"), según el ejemplo de la consigna.
- Se aplica al campo del credentialSubject, que entra en la firma. En la base, el contador es entero.
- Límite: 999999; superarlo es un error.

## 6. Codificación de proofValue
- Decisión: base64.
- Hallazgo: la regla escrita dice base64, pero el ejemplo (64 caracteres) es hex de 32 bytes.
- Razón: se sigue el texto normativo y no el ejemplo.
- Costo: la salida no se parece visualmente al ejemplo.

## 7. Persistencia de la VC
- Decisión: híbrida. JSON íntegro tal como se firmó, más columnas extraídas (numeroSocio y dni únicos, categoría, validUntil, estado).
- El JSON es la fuente de verdad y nunca se reconstruye desde las columnas.
- Costo: dos copias del dato.
- Límite: credentialStatus está firmado pero es mutable; cambiarlo invalidaría la firma. La revocación está fuera de alcance.

## 8. Foto
- Decisión: se guarda la URL tal como la ingresa el administrador (absoluta, http o https). El servidor no la descarga.
- Mejora futura: carga de archivo.

## 9. DNI duplicado
- Decisión: se rechaza con 409 (`DniDuplicadoException`). Dos capas:
  1. SELECT previo dentro de la transacción, antes de firmar. Sin condición de carrera porque
     BEGIN IMMEDIATE ya tomó el candado de escritura. Evita firmar una credencial que se descartaría.
  2. UNIQUE sobre `dni` como defensa en profundidad. Su violación (código extendido 2067 y columna
     `credentials.dni` en el mensaje) también se traduce a `DniDuplicadoException`. No es alcanzable
     desde el servicio mientras rija la capa 1; se conserva por escrituras de otro origen.
- Trade-off: identificar la columna por el texto del mensaje de SQLite es estable pero no es un
  contrato formal. Otro UNIQUE (`numero_socio`, `id`) no se reporta como DNI duplicado (cubierto por test).
- Privacidad: el mensaje de la excepción no incluye el DNI, porque los mensajes terminan en logs.
- Costo: un socio con credencial vencida no puede renovarla; edición y renovación están fuera de alcance.

## 10. Caracteres fuera del plano básico de Unicode
- Decisión: se serializan escapados (ej. 😀 → \uD83D\uDE00).
- Contexto: la regla 5 de la consigna pide no escapar caracteres no ASCII; el encoder de .NET lo cumple para tildes y ñ, no para emojis.
- Descartada: encoder propio (más código y más superficie de error).
- Costo: la firma sigue siendo reproducible porque el escape es determinista; un verificador en otro lenguaje tendría que replicarlo.
- Cubierto por: test Serialize_EscapesCharactersOutsideBasicPlane_KnownLimitation.
- Actualización: desde la decisión 15, la validación de entrada rechaza nombres con caracteres que no son
  letras, así que un emoji nunca llega a la firma. El escape queda como comportamiento conocido del
  serializador, no como un caso real del sistema.

## 11. Mecanismo de herencia entre UnsignedCredential y VerifiableCredential
- Decisión: se definen los modelos como VerifiableCredential herencia de UnsignedCredential.
- Contexto: es el conjunto de campos con el agregado del proof.
- Costo: cuando se instancie VerifiableCredential hay que construir el objeto a partir de UnsignedCredential con el proof escribiendo todos los campos.

## 12. Estado de credencial
- Decisión: Issue recibe el sujeto y el estado, con Active por defecto. El campo validUntil se carga con AddYears(1), desde el 29-feb da el 28-feb del año siguiente.

## 13. Concurrencia del alta
- Decisión: BeginTransaction() abre con BEGIN IMMEDIATE, toma el candado de escritura al iniciar la transacción. Las altas concurrentes esperan en lugar de leer el mismo número.
- Costo: el candado se sostiene mientras se firma. Hoy son microsegundos; si el Issuer fuera remoto, sería la duración de una llamada de red.

## 14. Acceso a datos
- Decisión: Dapper + Microsoft.Data.Sqlite en lugar de EF Core. El SQL y la transacción quedan explícitos. 
- Costo: sin migraciones.

## 15. Validación en la frontera
- Decisión: Validación en la frontera con DataAnnotations. Se rechazan formatos no canónicos (DNI solo dígitos) en lugar de normalizarlos. Nombres: solo letras Unicode. Cierra la decisión 10 (emojis). 201 sin Location: no hay GET por id. Errores no previstos → 500 ProblemDetails sin detalles internos (verificado por test). CORS por configuración (Cors__AllowedOrigins).

## 16. FrontEnd
- Decisión: UI en React + shadcn, por experiencia previa y priorizar la entrega en tiempo.

## 17. Docker
- Decisión: no se dockeriza; se documenta la ejecución local (`dotnet run` y `npm run dev`).
- Razón: la consigna la marca como opcional, y SQLite es embebido, así que no hay un servicio de base
  que orquestar con docker-compose.
- Mejora futura: Dockerfile multi-stage para la API (con un volumen para `wcv.db`) y otro para la UI
  servida como estáticos.