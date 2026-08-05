# Modelo de datos: ventana inicial y ciclo de vida

Status: Approved — Gate 2 passed; amendments 1–4 approved
Version: 1.4.0
Last updated: 2026-08-05

No se utiliza base de datos. Hay dos documentos JSON locales: preferencias
persistentes y un lease operativo recuperable.

## AppSettings

Ubicación: `%LOCALAPPDATA%\OpenFolder\settings.json`

| Campo | Tipo | Regla |
|---|---|---|
| `schemaVersion` | entero | `1` |
| `alias` | string | 1–63; `^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$`. **Reactivado en Enmienda 5**: editable, persistente y servido por el responder mDNS propio |
| `preferredPort` | entero | 1024–65535; inicial `8080` |
| `sharedFolder` | string | ruta absoluta local, canónica y accesible |
| `httpNoticeAccepted` | booleano | `false` hasta aceptar advertencia |

Valores iniciales: alias `clase` (heredado, sin efecto), puerto `8080` y
`%USERPROFILE%\Documents\Open Folder\Compartidos`.

### Reglas

- Escritura UTF-8 y atómica mediante archivo temporal en el mismo volumen.
- Campos desconocidos se ignoran para compatibilidad hacia adelante.
- Si falla sintaxis o validación, el archivo se mueve a
  `settings.invalid-<UTC>.json`, se restauran valores iniciales y se informa.
- No contiene credenciales, nombres de archivos, direcciones de clientes ni
  información de red persistente.

## EngineLease

Ubicación: `%LOCALAPPDATA%\OpenFolder\runtime\engine-lease.json`

| Campo | Tipo | Regla |
|---|---|---|
| `schemaVersion` | entero | `1` |
| `appInstanceId` | UUID | token aleatorio de la ejecución |
| `createdAtUtc` | fecha ISO-8601 | UTC |
| `engineVersion` | string | versión fijada, inicialmente `3.2.2` |
| `engineSha256` | string | 64 caracteres hexadecimales |
| `externalPort` | entero | 1024–65535 |
| `members` | lista | una entrada por interfaz local aprobada (`Private` o `Public`) |

### EngineMember

| Campo | Tipo | Regla |
|---|---|---|
| `pid` | entero | mayor que cero |
| `processStartedAtUtc` | fecha ISO-8601 | debe coincidir con el proceso |
| `executablePath` | string | ruta canónica bajo el paquete de Open Folder |
| `interfaceId` | string | identificador estable del adaptador |
| `listenAddress` | IPv4 | RFC1918 de la interfaz |
| `workingDirectory` | string | hijo de `runtime\instances` |

El lease se crea después de iniciar los procesos y antes de anunciar
direcciones. Se elimina después de detener y comprobar todos los miembros.

## RuntimeSnapshot

Objeto solo en memoria observado por la UI.

| Campo | Tipo |
|---|---|
| `state` | `Starting`, `Sharing`, `Stopped`, `Error`, `NoPrivateNetwork` |
| `mdnsAddress` | URI opcional (`http://<computername>.local:<port>/`) cuando la publicación DNS-SD fue confirmada; `null` en otro caso |
| `computerNameAddress` | URI opcional, automática y no editable (`http://<computername>:<port>/`) |
| `primaryIpAddress` | URI opcional |
| `alternativeAddresses` | lista de URI |
| `aliasAddress` | URI opcional (`http://<alias>.local:<port>/`). **Reactivado en Enmienda 5**: se completa cuando el responder propio está `Active`; `null` en otro caso |
| `aliasStatus` | `Published` (responder `Active`), `Unavailable` (responder `Unavailable` o `PartiallyActive`), `NotApplicable` |
| `lastFailure` | código seguro opcional |

### Transiciones válidas

```text
Starting -> Sharing
Starting -> NoPrivateNetwork
Starting -> Error
Sharing -> Stopped
Sharing -> Error
Sharing -> NoPrivateNetwork
Stopped -> Starting
NoPrivateNetwork -> Starting -> Sharing
Error -> Starting
```

La ventana principal solo acepta el snapshot inicial `Sharing` o
`NoPrivateNetwork`. Un snapshot `Error` durante bootstrap produce diálogo
independiente y cierre.

`NoPrivateNetwork` se conserva como identificador interno legado para evitar
una migración amplia del estado. Desde la versión 1.1.0 significa que no existe
una red local compatible, no que el perfil `Public` esté prohibido. La UI no
muestra ese identificador.

`computerNameAddress` se deriva en memoria de `Environment.MachineName` y del
puerto activo. No se persiste. Si el nombre no puede representarse como host
válido, el campo es `null` y las direcciones IP permanecen sin cambios.

### Presentación del código QR

`MainViewModel` deriva cuatro campos efímeros a partir de `RuntimeSnapshot`.
No se persisten ni forman parte del snapshot transferido.

| Campo | Tipo | Derivación |
|---|---|---|
| `QrCodeAddress` | `Uri?` | `snapshot.PrimaryIpAddress` cuando `snapshot.State == Sharing`; `null` en cualquier otro estado |
| `QrCodeImage` | `ImageSource?` | resultado de `QrCodeImageFactory.Create(QrModuleMatrix.FromAddress(...))` sobre `QrCodeAddress`; `null` si la URI no es codificable o el generador falla |
| `IsQrCodeVisible` | `bool` | `true` si y solo si `QrCodeAddress` no es `null` |
| `IsQrCodeUnavailable` | `bool` | `true` cuando `IsQrCodeVisible` es `true` y `QrCodeImage` es `null`; la UI muestra el marcador "QR no disponible" |

La regeneración se ejecuta una vez por `ApplySnapshot(next)`. El resultado se
congela (`Freeze()`) para que pueda leerse desde el hilo de UI sin restricción.
Ningún cliente remoto recibe la imagen ni la URL; la composición ocurre
íntegramente en el computador servidor.

## FileItem

Proyección efímera de un elemento bajo la raíz.

| Campo | Tipo | Regla |
|---|---|---|
| `name` | string | nombre de Windows validado |
| `relativePath` | string | nunca absoluto ni con escape de raíz |
| `kind` | `File` o `Directory` | reparse points no se proyectan |
| `size` | entero opcional | no negativo |
| `modifiedAt` | fecha | solo presentación |

## CopyOperation

Estado efímero de una copia.

| Campo | Tipo |
|---|---|
| `operationId` | UUID |
| `source` | ruta local canónica |
| `destinationRelativePath` | ruta confinada |
| `temporaryName` | nombre reservado no compartible |
| `bytesCopied` / `totalBytes` | enteros no negativos |
| `state` | `Validating`, `Copying`, `Promoting`, `Completed`, `Cancelled`, `Failed` |

Solo `Completed` puede promocionar el temporal al nombre visible.

## Migración

La versión inicial solo admite `schemaVersion: 1`. Una versión futura debe
incluir migración explícita y conservar copia de seguridad; nunca reinterpreta
silenciosamente una versión desconocida.

## Change history

### 1.5.0 — 2026-08-05

- `aliasAddress` deja de ser un campo heredado siempre `null` y vuelve a
  completarse cuando el responder mDNS propio está `Active` (Enmienda 5).
- `aliasStatus` pasa a reflejar el estado del responder propio, no la
  publicación DNS-SD del nombre del equipo (que se refleja en `mdnsAddress`).
- `AppSettings.alias` vuelve a ser una preferencia efectiva: editable,
  persistente y publicada. Conserva la misma validación de etiqueta DNS.

### 1.4.0 — 2026-08-05

- `RuntimeSnapshot` añade el campo `mdnsAddress` para la URI
  `<computername>.local:<port>/` cuando DNS-SD la confirma.
- `aliasAddress` queda marcado como campo público heredado, siempre `null`,
  sin uso en producción. `aliasStatus` mantiene su triestado pero ahora
  representa la publicación del nombre real del equipo.
- `AppSettings.alias` se documenta como heredado: válido y persistente pero
  sin efecto visible.

### 1.3.0 — 2026-08-05

- Se documenta la presentación local del código QR de la dirección IP
  principal: campos derivados del `RuntimeSnapshot`, sin persistencia ni
  exposición a la red. Cubre AC-17.

### 1.2.0 — 2026-08-04

- `RuntimeSnapshot` añade `computerNameAddress` como URI efímera, automática y
  no editable.
- No cambia el esquema persistente.

### 1.1.0 — 2026-08-04

- Los miembros del motor pueden corresponder a perfiles Windows `Private` o
  `Public`.
- Se documentó la semántica compatible del estado legado
  `NoPrivateNetwork`.
