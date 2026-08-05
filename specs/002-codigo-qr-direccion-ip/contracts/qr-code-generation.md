# Contract: Generación de matriz QR y resolución de dirección

Status: Approved — Gate 2 passed
Lock status: LOCKED
Last updated: 2026-08-05

## Interface

`FUNCTION QrModuleMatrix.FromAddress(Uri address)`

`FUNCTION MainViewModel.ResolveQrCodeAddress(RuntimeSnapshot snapshot)`

Ambas son funciones puras internas (no IPC, no HTTP); no exponen ninguna
capacidad nueva a la LAN ni a los estudiantes.

## Authorization

Solo el proceso de la aplicación de escritorio del profesor invoca estas
funciones, como parte del renderizado de su propia ventana principal. No hay
rol remoto ni acceso de red asociado.

## Request

### `QrModuleMatrix.FromAddress`

| Field | Type | Required | Constraints |
|---|---|---|---|
| `address` | `Uri` | yes | Absoluta, esquema `http` (mismo contrato que las direcciones de `network-addressing.md` de la feature 001) |

### `ResolveQrCodeAddress`

| Field | Type | Required | Constraints |
|---|---|---|---|
| `snapshot` | `RuntimeSnapshot` | yes | Cualquier snapshot válido producido por la feature 001 |

## Success

- `QrModuleMatrix.FromAddress`: retorna un `QrModuleMatrix` inmutable de
  tamaño N×N (N determinado por la longitud del contenido codificado y el
  nivel de corrección de errores M), donde cada módulo (`row`, `col`) es
  `true` (oscuro) o `false` (claro). El contenido codificado es exactamente
  `address.AbsoluteUri`.
- `ResolveQrCodeAddress`: retorna `snapshot.PrimaryIpAddress` si
  `snapshot.State == RuntimeState.Sharing`; en cualquier otro estado retorna
  `null`.

## Errors

| Status/code | Stable error code | Condition |
|---|---|---|
| `ArgumentNullException` | N/A (excepción de validación de argumento, no un `EngineFailureCode`) | `address` es `null` en `QrModuleMatrix.FromAddress` |
| `ArgumentException` | N/A | `address` no es absoluta o no es esquema `http` |

Ningún error de esta función se propaga a la UI como texto técnico; el
`MainViewModel` trata un `QrCodeAddress` nulo como "no mostrar QR" (AC-E1), no
como un error.

## Security properties

- El contenido codificado es siempre `PrimaryIpAddress.AbsoluteUri`: nunca
  incluye credenciales, tokens, alias `.local` ni rutas del sistema de
  archivos.
- La función no realiza E/S de red, disco ni proceso; es determinística y sin
  efectos secundarios.
- No introduce ninguna superficie de ataque nueva del lado del motor HFS ni
  del cliente remoto: es puramente una representación visual, en el equipo
  del profesor, de una dirección que ya es pública en la LAN.

## AC coverage

- AC-1: `QrModuleMatrix.FromAddress` produce la matriz que codifica
  exactamente la URL mostrada; `ResolveQrCodeAddress` selecciona esa URL solo
  en `Sharing`.
- AC-2: `ResolveQrCodeAddress` se reevalúa en cada `ApplySnapshot`, por lo que
  una nueva `PrimaryIpAddress` produce una nueva matriz.
- AC-E1: `ResolveQrCodeAddress` retorna `null` en `Starting`, `Stopped`,
  `Error` y `NoPrivateNetwork`.
- AC-NF1: `QrModuleMatrix.FromAddress` es síncrona, determinística y sin E/S;
  el tiempo de ejecución esperado es del orden de milisegundos para un
  contenido del tamaño de una URL LAN típica (ver `research.md`).

## Lock

Después del Gate 2 cambiar `Lock status` a `LOCKED`. Cualquier modificación
posterior exige `/sdd:amend` y aprobación humana.
