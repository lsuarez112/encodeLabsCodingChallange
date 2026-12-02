# Decisiones de diseño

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
- Regla: el Issuer es una interfaz que no conoce la persistencia; el controller solo habla con esa interfaz.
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
- Decisión: la garantía es el UNIQUE de la base, no un SELECT previo (condición de carrera), se rechaza con 409; índice único sobre el DNI normalizado (solo dígitos).
- Costo: un socio con credencial vencida no puede renovarla; edición y renovación están fuera de alcance.

## 10. Caracteres fuera del plano básico de Unicode
- Decisión: se serializan escapados (ej. 😀 → \uD83D\uDE00).
- Contexto: la regla 5 de la consigna pide no escapar caracteres no ASCII; el encoder de .NET lo cumple para tildes y ñ, no para emojis.
- Descartada: encoder propio (más código y más superficie de error).
- Costo: la firma sigue siendo reproducible porque el escape es determinista; un verificador en otro lenguaje tendría que replicarlo.
- Cubierto por: test Serialize_EscapesCharactersOutsideBasicPlane_KnownLimitation.

## 11. Mecanismo de herencia entre UnsignedCredential y VerifiableCredential
- Decisión: se definen los modelos como VerifiableCredential herencia de UnsignedCredential.
- Contexto: es el conjunto de campos con el agregado del proof.
- Costo: cuando se instancie VerifiableCredential hay que construir el objeto a partir de UnsignedCredential con el proof escribiendo todos los campos.

## 12. Estado de credencial
- Decisión: Issue recibe el sujeto y el estado, con Active por defecto. El campo validUntil se carga con AddYears(1), para que en un 29 de febrero de 28 de febrero.

## 13. Concurrencia del alta
- Decisión: BeginTransaction() abre con BEGIN IMMEDIATE, toma el candado de escritura al iniciar la transacción. Las altas concurrentes esperan en lugar de leer el mismo número.
- Costo: el candado se sostiene mientras se firma. Hoy son microsegundos; si el Issuer fuera remoto, sería la duración de una llamada de red.

## 14. Acceso a datos
- Decisión: Dapper + Microsoft.Data.Sqlite en lugar de EF Core. El SQL y la transacción quedan explícitos. 
- Costo: sin migraciones.






## Pendientes
- Serialización canónica (encoder Unicode, orden de claves, fechas).
- Cálculo de validUntil.
- Clave HMAC por variable de entorno.
- Mapeo de estado 0/1/2 en el listado.