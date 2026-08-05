# Tasks: Código QR de la dirección IP

Status: Approved — Gate 3 passed; Gate 5 documental pendiente de
  reauditoría (TASK-009). La republicación del portable (TASK-008) se
  completó con SDK .NET 10.0.302 x64; la verificación humana del QR
  se documenta en `acceptance-results.md` cuando se complete TASK-110
  del feature 001.
Version: 0.2.0
Last updated: 2026-08-05

## Plan reference

Implements: `specs/002-codigo-qr-direccion-ip/plan.md`

## Tasks

- [x] **TASK-001** [S] Escribir pruebas de `QrModuleMatrix`
  - Tests: AC-1, AC-NF1; validación de `address` nulo/no-HTTP según
    `contracts/qr-code-generation.md`
  - Files: `tests/OpenFolder.Core.Tests/Networking/QrModuleMatrixTests.cs`
  - Depends on: none

- [x] **TASK-002** [S] Agregar dependencia `QRCoder` e implementar `QrModuleMatrix`
  - Satisfies: AC-1, AC-NF1
  - Plan: `plan.md` § QrModuleMatrix
  - Contract: `specs/002-codigo-qr-direccion-ip/contracts/qr-code-generation.md`
  - Files: `src/OpenFolder.Core/OpenFolder.Core.csproj`,
    `src/OpenFolder.Core/Networking/QrModuleMatrix.cs`
  - Depends on: TASK-001

- [x] **TASK-003** [S] Escribir pruebas de `QrCodeImageFactory`
  - Tests: AC-1, AC-NF1 (imagen no nula, congelada, dimensiones proporcionales
    a la matriz)
  - Files: `tests/OpenFolder.Core.Tests/Presentation/QrCodeImageFactoryTests.cs`
  - Depends on: TASK-002

- [x] **TASK-004** [S] Implementar `QrCodeImageFactory`
  - Satisfies: AC-1, AC-NF1
  - Plan: `plan.md` § QrCodeImageFactory
  - Files: `src/OpenFolder.App/Presentation/QrCodeImageFactory.cs`
  - Depends on: TASK-003

- [x] **TASK-005** [S] Escribir pruebas de `MainViewModel` para las propiedades del QR
  - Tests: AC-1, AC-2, AC-E1 (estados Sharing con dirección, cambio de
    dirección tras `ApplySnapshot`, y Starting/Stopped/Error/NoPrivateNetwork
    sin QR)
  - Files: `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`
  - Depends on: TASK-004

- [x] **TASK-006** [S] Implementar `QrCodeAddress`/`QrCodeImage`/`IsQrCodeVisible` en `MainViewModel`
  - Satisfies: AC-1, AC-2, AC-E1
  - Plan: `plan.md` § MainViewModel.QrCodeAddress / QrCodeImage
  - Contract: `specs/002-codigo-qr-direccion-ip/contracts/qr-code-generation.md`
  - Files: `src/OpenFolder.App/Presentation/MainViewModel.cs`
  - Depends on: TASK-005

- [x] **TASK-007** [S] Mostrar el QR en `MainWindow`
  - Satisfies: AC-1, AC-E1
  - Plan: `plan.md` § MainWindow QR display
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml`
  - Depends on: TASK-006

- [x] **TASK-008** [S] Republicar el portable para prueba humana
  - Files: artefactos ignorados bajo `artifacts/human-test/`
  - El portable win-x64 autocontenido se regenera con SDK .NET 10.0.302
    x64 en `artifacts/human-test/open-folder/OpenFolder.exe` y se
    reempaqueta como `artifacts/human-test/OpenFolder-win-x64.zip`. La
    suite asociada (TASK-094 del feature 001) está verde: 173 unit + 33
    integration + 2 omitidos.
  - Depends on: TASK-007

- [ ] **TASK-009** [S] Validar suite completa y matriz de trazabilidad
  - Files: `specs/002-codigo-qr-direccion-ip/acceptance-results.md`,
    `specs/002-codigo-qr-direccion-ip/traceability.md`
  - Depends on: TASK-008
  - Satisfies: evidencia de AC-1, AC-2, AC-E1, AC-NF1 para Gate 5.

## Legend

- `[S]`: menos de una hora.
- `[M]`: una a tres horas.
- `[L]`: tres a seis horas; dividir salvo justificación.
- `[P]`: paralelizable sin escrituras compartidas.

## Gate 3

- [x] Cada implementación tiene una prueba anterior.
- [x] Ninguna tarea modifica más de tres archivos sin justificación.
- [x] Las pruebas citan AC concretos.
- [x] Las implementaciones citan plan y contratos concretos.
- [x] Las dependencias forman un DAG (secuencia lineal TASK-001…TASK-009).
- [x] Las tareas `[P]` no comparten destinos de escritura (no hay tareas `[P]`
  en esta feature).
- [x] Aprobado por: Camilo Moreno, 2026-08-05
