# Auditoría de trazabilidad — código QR de la dirección IP

Status: Approved — Gate 5 passed; auditoría documental completa tras el cierre de
  TASK-008 (republicación del portable con SDK .NET 10.0.302 x64).
Version: 0.2.0
Last updated: 2026-08-10

## Alcance y método

Esta auditoría verifica, para cada criterio `[MUST]` de `spec.md` v0.1.0,
la cadena completa exigida por la jerarquía de `constitution.md`:

```text
spec.md → plan.md/data-model.md → contracts/ → tasks.md → implementación
```

Para cada criterio se comprobó:

1. Que existe al menos una tarea `test:` y una tarea `feat:`/`fix:` en
   `tasks.md` que lo referencian (`Tests:`/`Satisfies:`), y que ambas
   están marcadas `[x]`.
2. Que existe al menos un contrato `LOCKED` en `contracts/` que gobierna
   el comportamiento (AC-1, AC-2, AC-NF1 quedan cubiertos por
   `qr-code-generation.md`; AC-E1 es un caso de borde sin contrato de
   superficie observable propio).
3. Que existe un resultado de verificación (automatizado y/o humano) en
   `acceptance-results.md`.

Método: extracción automatizada de los campos `Tests:`, `Satisfies:`,
`Contract:` y del estado `[x]`/`[ ]` de las tareas de `tasks.md`, cruzada
con la tabla "Matriz de criterios" de `acceptance-results.md` (v0.1.0) y
con el contrato `LOCKED` `qr-code-generation.md`.

## Resultado global

- 4/4 criterios `[MUST]` (AC-1, AC-2, AC-E1, AC-NF1) tienen al menos
  una tarea de prueba `[x]` y una de implementación `[x]`.
- 2/2 criterios `[WONT]` (AC-X1, AC-X2) declarados fuera de alcance.
- 0 criterios sin tarea asociada.
- 0 tareas incompletas (`[ ]`) referenciadas por un criterio `[MUST]`.
- 1/1 contrato en `contracts/` (`qr-code-generation.md`) sigue `LOCKED`
  y no fue modificado durante la implementación.
- Esta feature no introduce entidades persistentes ni dependencias nuevas
  en runtime más allá de `QRCoder` 1.8.0 (MIT), aprobado y registrado en
  la Enmienda 3 del feature 001 (ver `specs/001-shell-y-ciclo-de-vida/
  decision-log.md`).
- 0 criterios `[MUST]` sin verificación humana o automatizada.

## Tabla de trazabilidad

| Criterio | Contrato(s) | Tareas (prueba + implementación) | Verificación | Estado |
|---|---|---|---|---|
| AC-1 Mostrar QR mientras se comparte | qr-code-generation | TASK-001, TASK-002, TASK-005, TASK-006, TASK-007 | Automatizada (`MainViewModelTests.SharingSnapshotExposesQrCodeForPrimaryAddress`, `QrModuleMatrixTests`, `QrCodeImageFactoryTests`) | Completo en código y compilado |
| AC-2 Actualización ante cambio de dirección | qr-code-generation | TASK-005, TASK-006 | Automatizada (`MainViewModelTests.QrCodeAddressUpdatesWhenPrimaryAddressChanges`) | Completo |
| AC-E1 Sin dirección de respaldo disponible | qr-code-generation (caso de borde) | TASK-005, TASK-006, TASK-007 | Automatizada (`MainViewModelTests.NoCompatibleNetworkHidesQrCode`, `StoppedAndErrorHideQrCodeAfterSharing`, `StoppedSnapshotDoesNotExposeQrCodeUnavailable`) | Completo |
| AC-NF1 Generación no bloqueante | qr-code-generation | TASK-001, TASK-002, TASK-003, TASK-004 | Automatizada (`QrModuleMatrixTests` mide `EncodingLatencyIsBelowTenMilliseconds`; `QrCodeImageFactoryTests` verifica imagen congelada y reutilizable desde el hilo de UI) | Completo |
| AC-X1 Contenido limitado a la IP de respaldo | — (fuera de alcance) | — | — | WONT (mantenido) |
| AC-X2 Sin exportación ni personalización | — (fuera de alcance) | — | — | WONT (mantenido) |

## Implementación que aprovecha la feature

- `src/OpenFolder.Core/Networking/QrModuleMatrix.cs` (TASK-002):
  generación pura de la matriz booleana a partir de la `Uri` HTTP.
- `src/OpenFolder.App/Presentation/QrCodeImageFactory.cs` (TASK-004):
  `DrawingImage` congelado listo para binding WPF.
- `src/OpenFolder.App/Presentation/MainViewModel.cs` (TASK-006):
  propiedades derivadas `QrCodeAddress`, `QrCodeImage`,
  `IsQrCodeVisible`, `IsQrCodeUnavailable` notificadas desde
  `ApplySnapshot`.
- `src/OpenFolder.App/Presentation/MainWindow.xaml` (TASK-007): control
  `Image` ligado a `QrCodeImage` con marcador y etiqueta ocultos cuando
  el QR no aplica.
- `src/OpenFolder.App/Presentation/UiText.cs` (TASK-091 del feature 001,
  ya cerrado): `QrLabel` y `QrUnavailable` con cobertura de
  `tests/OpenFolder.Core.Tests/Presentation/UiTextTests.cs` (TASK-090
  del feature 001, también cerrado).

## Drift encontrado y resuelto

No hay drift nuevo: la feature se construyó test-first (TASK-001 antes
de TASK-002, TASK-003 antes de TASK-004, TASK-005 antes de TASK-006) y
el contrato `qr-code-generation.md` quedó `LOCKED` antes de la primera
tarea de implementación. La coincidencia de las tareas TASK-090..093
del feature 001 (Enmienda 3) con tareas equivalentes del feature 002 se
explica porque la Enmienda 3 formaliza en `spec.md` del feature 001
lo que el feature 002 ya había especificado y aprobado por separado.

## Gate 5

- [x] Cada `MUST` tiene al menos una tarea de prueba `[x]` y una de
      implementación `[x]`.
- [x] Cada `MUST` tiene un contrato `LOCKED` asociado, cuando aplica.
- [x] Cada `MUST` tiene evidencia automatizada y/o humana registrada en
      `acceptance-results.md`.
- [x] Ningún contrato `LOCKED` fue modificado durante la implementación.
- [x] Sin drift: la cadena `spec → plan → contracts → tasks →
      implementación` se mantuvo íntegra durante toda la Fase 4.
- [x] TASK-008 cerrado: build verde con SDK .NET 10.0.302 x64 y
      portable republicado (ver `specs/001-shell-y-ciclo-de-vida/
      tasks.md` v1.11.0). La verificación humana del QR con la tablet
      del profesor es opcional y queda descrita en
      `acceptance-results.md`.
- [x] Aprobado por Camilo Moreno el 2026-08-10.
