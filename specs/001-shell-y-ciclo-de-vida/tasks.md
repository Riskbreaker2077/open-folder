# Lista de tareas: ventana inicial y ciclo de vida

Status: Approved — Gates 1–5 passed; 32/32 MUST + 1/1 SHOULD trazados;
  TASK-110 cerrada y Gate 5 aprobado por el responsable del proyecto.
Version: 1.13.0
Last updated: 2026-08-10

## Plan reference

Implements: `specs/001-shell-y-ciclo-de-vida/plan.md` v1.0.0

## Reglas de ejecución

- Cada tarea corresponde a un commit y a una sesión de implementación.
- Ninguna tarea modifica más de tres archivos indicados.
- Una prueba falla primero; la tarea de implementación siguiente la hace pasar.
- Los contratos `LOCKED` no se modifican durante la Fase 4.
- `[P]` solo indica que puede ejecutarse en paralelo con otras tareas `[P]` que
  tengan satisfechas sus dependencias y no compartan archivos.

## 1. Base del repositorio

- [x] **TASK-001** [S] Crear la solución y reglas comunes
  - Files: `OpenFolder.sln`, `Directory.Build.props`
  - Depends on: none
  - Satisfies: habilita la estructura aprobada; no implementa un AC.

- [x] **TASK-002** [S] Crear los proyectos de producción
  - Files: `OpenFolder.sln`, `src/OpenFolder.Core/OpenFolder.Core.csproj`,
    `src/OpenFolder.App/OpenFolder.App.csproj`
  - Depends on: TASK-001
  - Satisfies: habilita la estructura aprobada; no implementa un AC.

- [x] **TASK-003** [S] Crear el punto de entrada mínimo de WPF
  - Files: `src/OpenFolder.App/App.xaml`,
    `src/OpenFolder.App/App.xaml.cs`
  - Crea una aplicación sin `StartupUri`; el bootstrap decidirá si muestra la
    ventana principal o el diálogo fatal.
  - Depends on: TASK-002
  - Satisfies: habilita el arranque WPF sin anticipar comportamiento de AC-1.

- [x] **TASK-004** [S] Excluir artefactos locales de compilación
  - Files: `.gitignore`
  - Excluye `bin`, `obj`, resultados de pruebas, artefactos de benchmarks y
    metadatos locales del IDE sin ocultar fuentes ni el binario HFS fijado.
  - Depends on: TASK-003
  - Satisfies: mantiene cada commit limitado a fuentes y evidencia intencional.

- [x] **TASK-005** [S] Crear los proyectos de pruebas
  - Files: `OpenFolder.sln`,
    `tests/OpenFolder.Core.Tests/OpenFolder.Core.Tests.csproj`,
    `tests/OpenFolder.IntegrationTests/OpenFolder.IntegrationTests.csproj`
  - Depends on: TASK-004
  - Satisfies: habilita la estrategia de pruebas; no implementa un AC.

- [x] **TASK-006** [S] Declarar la política de ejecución de MSTest
  - Files: `tests/OpenFolder.Core.Tests/MSTestSettings.cs`,
    `tests/OpenFolder.IntegrationTests/MSTestSettings.cs`
  - Las pruebas unitarias pueden ejecutarse en paralelo por método; las pruebas
    de integración se ejecutan en serie para no compartir procesos, puertos ni
    estado de Windows.
  - Depends on: TASK-005
  - Satisfies: hace explícita y determinista la ejecución de pruebas.

- [x] **TASK-007** [S] Configurar referencias y ejecutar pruebas de humo
  - Files: `src/OpenFolder.App/OpenFolder.App.csproj`,
    `tests/OpenFolder.Core.Tests/OpenFolder.Core.Tests.csproj`,
    `tests/OpenFolder.IntegrationTests/OpenFolder.IntegrationTests.csproj`
  - Verifica `dotnet build` y `dotnet test` vacíos en Windows x64.
  - Depends on: TASK-006
  - Satisfies: base verificable para todos los AC.

## 2. Preferencias y modelo operativo

- [x] **TASK-008** [S] [P] Escribir pruebas de validación de `AppSettings`
  - Files: `tests/OpenFolder.Core.Tests/Settings/AppSettingsTests.cs`
  - Tests: AC-3, AC-8, AC-E3.
  - Contract: `contracts/settings.md`; model: `data-model.md → AppSettings`.
  - Depends on: TASK-007

- [x] **TASK-009** [S] Implementar `AppSettings` y sus reglas
  - Files: `src/OpenFolder.Core/Settings/AppSettings.cs`,
    `src/OpenFolder.Core/Settings/SettingsValidation.cs`
  - Contract: `contracts/settings.md`
  - Depends on: TASK-008
  - Satisfies: AC-3, AC-8, AC-E3.

- [x] **TASK-010** [S] [P] Escribir pruebas de carga y guardado atómico
  - Files: `tests/OpenFolder.Core.Tests/Settings/SettingsStoreTests.cs`
  - Tests: AC-3, AC-8, AC-E9.
  - Contract: `contracts/settings.md`
  - Depends on: TASK-009

- [x] **TASK-011** [M] Implementar `SettingsStore`
  - Files: `src/OpenFolder.Core/Settings/SettingsStore.cs`,
    `src/OpenFolder.Core/Settings/SettingsLoadResult.cs`
  - Contract: `contracts/settings.md`
  - Depends on: TASK-010
  - Satisfies: AC-3, AC-8, AC-E9.

- [x] **TASK-012** [S] [P] Escribir pruebas de estados y transiciones
  - Files: `tests/OpenFolder.Core.Tests/Runtime/RuntimeSnapshotTests.cs`
  - Tests: AC-1, AC-10, AC-E1, AC-E2, AC-E6.
  - Model: `data-model.md → RuntimeSnapshot`.
  - Depends on: TASK-007

- [x] **TASK-013** [S] Implementar el modelo de estado observable
  - Files: `src/OpenFolder.Core/Runtime/RuntimeSnapshot.cs`,
    `src/OpenFolder.Core/Runtime/RuntimeStateMachine.cs`
  - Contract: `contracts/engine-lifecycle.md`
  - Depends on: TASK-012
  - Satisfies: AC-1, AC-10, AC-E1, AC-E2, AC-E6.

## 3. Confinamiento y operaciones de archivos

- [x] **TASK-014** [M] [P] Escribir pruebas adversariales de confinamiento
  - Files: `tests/OpenFolder.Core.Tests/Files/PathConfinementTests.cs`
  - Tests: AC-E5, AC-E7; incluye `..`, rutas de dispositivo, junctions,
    symlinks, nombres reservados y comparación de prefijos engañosa.
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-007

- [x] **TASK-015** [M] Implementar canonicalización y confinamiento
  - Files: `src/OpenFolder.Core/Files/PathConfinement.cs`,
    `src/OpenFolder.Core/Files/PathValidationResult.cs`
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-014
  - Satisfies: AC-E5, AC-E7.

- [x] **TASK-016** [S] [P] Escribir pruebas de creación y enumeración
  - Files: `tests/OpenFolder.Core.Tests/Files/SharedFolderCatalogTests.cs`
  - Tests: AC-3, AC-6, AC-NF2.
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-015

- [x] **TASK-017** [M] Implementar catálogo y creación de carpetas
  - Files: `src/OpenFolder.Core/Files/FileItem.cs`,
    `src/OpenFolder.Core/Files/SharedFolderCatalog.cs`
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-016
  - Satisfies: AC-3, AC-6, base de AC-NF2.

- [x] **TASK-018** [M] [P] Escribir pruebas de copia transaccional
  - Files: `tests/OpenFolder.Core.Tests/Files/CopyOperationTests.cs`,
    `tests/OpenFolder.Core.Tests/Files/CopyFaultTests.cs`
  - Tests: AC-4, AC-5, AC-15, AC-16, AC-E7, AC-E8.
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-015

- [x] **TASK-019** [M] Implementar copia temporal, progreso y cancelación
  - Files: `src/OpenFolder.Core/Files/CopyOperation.cs`,
    `src/OpenFolder.Core/Files/FileCopyService.cs`,
    `src/OpenFolder.Core/Files/CopyConflictPolicy.cs`
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-018
  - Satisfies: AC-4, AC-5, AC-15, AC-16, AC-E7, AC-E8.

- [x] **TASK-020** [S] [P] Escribir pruebas de renombrado y contrato de Papelera
  - Files: `tests/OpenFolder.Core.Tests/Files/FileMutationServiceTests.cs`
  - Tests: AC-6, AC-15, AC-E4, AC-E5.
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-015

- [x] **TASK-021** [M] Implementar renombrado y puerto de Papelera
  - Files: `src/OpenFolder.Core/Files/FileMutationService.cs`,
    `src/OpenFolder.Core/Files/IRecycleBin.cs`
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-020
  - Satisfies: AC-6, AC-15, AC-E4, AC-E5.

- [x] **TASK-022** [S] Escribir prueba Windows de envío a la Papelera
  - Files: `tests/OpenFolder.IntegrationTests/Windows/RecycleBinTests.cs`
  - Tests: AC-6, AC-E4.
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-021

- [x] **TASK-023** [S] Implementar adaptador `WindowsRecycleBin`
  - Files: `src/OpenFolder.App/Windows/Files/WindowsRecycleBin.cs`
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-022
  - Satisfies: AC-6, AC-E4.

## 4. Binario, configuración y procesos HFS

- [x] **TASK-024** [S] Incorporar el artefacto oficial HFS 3.2.2
  - Files: `engines/hfs/hfs.exe`, `engines/hfs/LICENSE.txt`,
    `engines/hfs/THIRD-PARTY-NOTICES.md`
  - Descarga únicamente desde la release oficial; registra procedencia y
    obligaciones GPL-3.0. No ejecuta el binario en esta tarea.
  - Depends on: TASK-007
  - Satisfies: prerrequisito verificable de AC-E1 y AC-12.

- [x] **TASK-025** [S] Escribir pruebas del manifest y checksum del motor
  - Files: `tests/OpenFolder.Core.Tests/Engine/EngineManifestTests.cs`
  - Tests: AC-E1, AC-E10.
  - Contract: `contracts/engine-lifecycle.md`, `contracts/hfs-config.md`
  - Depends on: TASK-024

- [x] **TASK-026** [S] Implementar manifest y verificador de integridad
  - Files: `src/OpenFolder.Core/Engine/EngineManifest.cs`,
    `src/OpenFolder.Core/Engine/EngineIntegrityVerifier.cs`,
    `engines/hfs/manifest.json`
  - Contract: `contracts/engine-lifecycle.md`, `contracts/hfs-config.md`
  - Depends on: TASK-025
  - Satisfies: AC-E1, AC-E10.

- [x] **TASK-027** [S] Escribir pruebas del generador de configuración HFS
  - Files: `tests/OpenFolder.Core.Tests/Engine/HfsConfigWriterTests.cs`
  - Tests: AC-12, AC-E1, AC-E5.
  - Contract: `contracts/hfs-config.md`
  - Depends on: TASK-026

- [x] **TASK-028** [M] Implementar configuración HFS determinista
  - Files: `src/OpenFolder.Core/Engine/HfsConfig.cs`,
    `src/OpenFolder.Core/Engine/HfsConfigWriter.cs`
  - Contract: `contracts/hfs-config.md`
  - Depends on: TASK-027
  - Satisfies: AC-12, AC-E1, AC-E5.

- [x] **TASK-029** [M] Escribir pruebas de proceso y health check
  - Files: `tests/OpenFolder.IntegrationTests/Engine/HfsProcessTests.cs`,
    `tests/OpenFolder.IntegrationTests/Engine/HfsHealthProbeTests.cs`
  - Tests: AC-1, AC-9, AC-11, AC-E1, AC-E2.
  - Contract: `contracts/engine-lifecycle.md`
  - Depends on: TASK-028

- [x] **TASK-030** [M] Implementar proceso HFS y health probe
  - Files: `src/OpenFolder.Core/Engine/HfsProcess.cs`,
    `src/OpenFolder.Core/Engine/HfsHealthProbe.cs`,
    `src/OpenFolder.Core/Engine/EngineFailureCode.cs`
  - Contract: `contracts/engine-lifecycle.md`
  - Depends on: TASK-029
  - Satisfies: AC-1, AC-9, AC-11, AC-E1, AC-E2.

- [x] **TASK-031** [M] Escribir pruebas de lease y huérfanos
  - Files: `tests/OpenFolder.Core.Tests/Engine/EngineLeaseTests.cs`,
    `tests/OpenFolder.IntegrationTests/Engine/OrphanRecoveryTests.cs`
  - Tests: AC-2, AC-11, AC-E10.
  - Contract: `contracts/engine-lifecycle.md`
  - Depends on: TASK-030

- [x] **TASK-032** [M] Implementar lease y recuperación fail-closed
  - Files: `src/OpenFolder.Core/Engine/EngineLease.cs`,
    `src/OpenFolder.Core/Engine/EngineLeaseStore.cs`,
    `src/OpenFolder.Core/Engine/OrphanRecovery.cs`
  - Contract: `contracts/engine-lifecycle.md`
  - Depends on: TASK-031
  - Satisfies: AC-2, AC-11, AC-E10.

## 5. Red, puerto y alias

- [x] **TASK-033** [M] [P] Escribir pruebas de selección de interfaces y puerto
  - Files: `tests/OpenFolder.Core.Tests/Networking/NetworkSelectionTests.cs`,
    `tests/OpenFolder.Core.Tests/Networking/PortSelectionTests.cs`
  - Tests: AC-7, AC-9, AC-13, AC-E6.
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-007

- [x] **TASK-034** [M] Implementar selección pura de red y puerto
  - Files: `src/OpenFolder.Core/Networking/NetworkCandidate.cs`,
    `src/OpenFolder.Core/Networking/NetworkSelection.cs`,
    `src/OpenFolder.Core/Networking/PortSelection.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-033
  - Satisfies: AC-7, AC-9, AC-13, AC-E6.

- [x] **TASK-035** [M] Escribir pruebas Windows del inventario de red
  - Files: `tests/OpenFolder.IntegrationTests/Windows/WindowsNetworkInventoryTests.cs`
  - Tests: AC-7, AC-13, AC-E6.
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-034

- [x] **TASK-036** [M] Implementar inventario y eventos de red de Windows
  - Files: `src/OpenFolder.App/Windows/Networking/WindowsNetworkInventory.cs`,
    `src/OpenFolder.App/Windows/Networking/NetworkProfileInterop.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-035
  - Satisfies: AC-7, AC-13, AC-E6.

- [x] **TASK-037** [M] Escribir pruebas Windows del publicador mDNS
  - Files: `tests/OpenFolder.IntegrationTests/Windows/WindowsMdnsPublisherTests.cs`
  - Tests: AC-7, AC-8, AC-E3, AC-E6.
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-034

- [x] **TASK-038** [M] Implementar publicador DNS-SD/mDNS nativo
  - Files: `src/OpenFolder.App/Windows/Networking/WindowsMdnsPublisher.cs`,
    `src/OpenFolder.App/Windows/Networking/DnsServiceInterop.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-037
  - Satisfies: AC-7, AC-8, AC-E3, AC-E6.

- [x] **TASK-039** [M] Escribir pruebas del grupo transaccional HFS
  - Files: `tests/OpenFolder.IntegrationTests/Engine/EngineGroupTests.cs`
  - Tests: AC-1, AC-9, AC-10, AC-11, AC-E1, AC-E2, AC-E6.
  - Contract: `contracts/engine-lifecycle.md`,
    `contracts/network-addressing.md`
  - Depends on: TASK-030, TASK-032, TASK-034

- [x] **TASK-040** [M] Implementar `EngineGroup`
  - Files: `src/OpenFolder.Core/Engine/EngineGroup.cs`,
    `src/OpenFolder.Core/Engine/EngineGroupResult.cs`
  - Contract: `contracts/engine-lifecycle.md`,
    `contracts/network-addressing.md`
  - Depends on: TASK-039
  - Satisfies: AC-1, AC-9, AC-10, AC-11, AC-E1, AC-E2, AC-E6.

## 6. Bootstrap y ventana WPF

- [x] **TASK-041** [M] Escribir pruebas de instancia única y bootstrap
  - Files: `tests/OpenFolder.IntegrationTests/App/BootstrapCoordinatorTests.cs`,
    `tests/OpenFolder.IntegrationTests/App/SingleInstanceTests.cs`
  - Tests: AC-1, AC-2, AC-3, AC-14, AC-E1, AC-E6, AC-E9, AC-E10.
  - Contract: `contracts/engine-lifecycle.md`, `contracts/settings.md`
  - Depends on: TASK-011, TASK-013, TASK-032, TASK-036, TASK-038, TASK-040

- [x] **TASK-042** [M] Implementar instancia única y bootstrap
  - Files: `src/OpenFolder.App/Bootstrap/SingleInstanceCoordinator.cs`,
    `src/OpenFolder.App/Bootstrap/BootstrapCoordinator.cs`,
    `src/OpenFolder.App/App.xaml.cs`
  - Contract: `contracts/engine-lifecycle.md`, `contracts/settings.md`
  - Depends on: TASK-041
  - Satisfies: AC-1, AC-2, AC-3, AC-14, AC-E1, AC-E6, AC-E9, AC-E10.

- [x] **TASK-043** [M] Escribir pruebas del ViewModel principal
  - Files: `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`
  - Tests: AC-7, AC-8, AC-10, AC-13, AC-14, AC-E2, AC-E3, AC-E6.
  - Contract: `contracts/network-addressing.md`,
    `contracts/engine-lifecycle.md`
  - Depends on: TASK-013, TASK-017, TASK-019, TASK-021, TASK-040

- [x] **TASK-044** [M] Implementar `MainViewModel`
  - Files: `src/OpenFolder.App/Presentation/MainViewModel.cs`,
    `src/OpenFolder.App/Presentation/ObservableObject.cs`,
    `src/OpenFolder.App/Presentation/UiText.cs`
  - Contract: `contracts/network-addressing.md`,
    `contracts/engine-lifecycle.md`, `contracts/file-operations.md`
  - Depends on: TASK-043
  - Satisfies: AC-7, AC-8, AC-10, AC-13, AC-14, AC-E2, AC-E3, AC-E6.

- [x] **TASK-045** [M] Escribir pruebas de comportamiento de la ventana
  - Files: `tests/OpenFolder.IntegrationTests/App/MainWindowTests.cs`
  - Tests: AC-4, AC-5, AC-6, AC-7, AC-10, AC-15, AC-16, AC-E4.
  - Contract: `contracts/file-operations.md`,
    `contracts/network-addressing.md`
  - Depends on: TASK-044

- [x] **TASK-046** [M] Implementar shell WPF tipo carpeta
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml`,
    `src/OpenFolder.App/Presentation/MainWindow.xaml.cs`
  - Contract: `contracts/file-operations.md`,
    `contracts/network-addressing.md`
  - Depends on: TASK-045
  - Satisfies: AC-4, AC-5, AC-6, AC-7, AC-10, AC-15, AC-16, AC-E4.
  - Regression 2026-08-04: una prueba que muestra la ventana verifica que los
    bindings de solo lectura no intenten escribir en el ViewModel.

- [x] **TASK-047** [S] Escribir pruebas del diálogo fatal y cierre
  - Files: `tests/OpenFolder.IntegrationTests/App/AppLifetimeTests.cs`
  - Tests: AC-11, AC-16, AC-E1.
  - Contract: `contracts/engine-lifecycle.md`
  - Depends on: TASK-042, TASK-046

- [x] **TASK-048** [M] Implementar diálogo fatal y cierre coordinado
  - Files: `src/OpenFolder.App/Presentation/FatalErrorDialog.xaml`,
    `src/OpenFolder.App/Presentation/FatalErrorDialog.xaml.cs`,
    `src/OpenFolder.App/Bootstrap/AppLifetimeCoordinator.cs`
  - Contract: `contracts/engine-lifecycle.md`,
    `contracts/file-operations.md`
  - Depends on: TASK-047
  - Satisfies: AC-11, AC-16, AC-E1.

## 7. Validación integrada y rendimiento

- [x] **TASK-049** [M] Escribir matriz E2E de permisos HFS
  - Files: `tests/OpenFolder.IntegrationTests/E2E/HfsReadOnlyE2ETests.cs`,
    `tests/OpenFolder.IntegrationTests/Fixtures/HfsFixture.cs`
  - Tests: AC-12, AC-E5; lista, descarga, upload, delete y API administrativa.
  - Contract: `contracts/hfs-config.md`
  - Depends on: TASK-040

- [x] **TASK-050** [M] Corregir integración HFS hasta satisfacer el contrato
  - Files: `src/OpenFolder.Core/Engine/HfsConfigWriter.cs`,
    `src/OpenFolder.Core/Engine/HfsHealthProbe.cs`
  - Contract: `contracts/hfs-config.md`; no cambia el contrato.
  - Depends on: TASK-049
  - Satisfies: AC-12, AC-E5.

- [x] **TASK-051** [M] Escribir pruebas de reconciliación de red
  - Files: `tests/OpenFolder.IntegrationTests/E2E/NetworkRecoveryE2ETests.cs`
  - Tests: AC-7, AC-10, AC-E2, AC-E6.
  - Contract: `contracts/network-addressing.md`,
    `contracts/engine-lifecycle.md`
  - Depends on: TASK-038, TASK-040, TASK-048

- [x] **TASK-052** [M] Implementar reconciliación entre red, HFS y UI
  - Files: `src/OpenFolder.App/Bootstrap/NetworkReconciler.cs`,
    `src/OpenFolder.App/App.xaml.cs`
  - Contract: `contracts/network-addressing.md`,
    `contracts/engine-lifecycle.md`
  - Depends on: TASK-051
  - Satisfies: AC-7, AC-10, AC-E2, AC-E6.

- [x] **TASK-053** [M] Crear benchmarks automatizados de inicio e interfaz
  - Files: `tests/OpenFolder.IntegrationTests/Performance/StartupBenchmarks.cs`,
    `tests/OpenFolder.IntegrationTests/Performance/FolderUiBenchmarks.cs`
  - Tests: AC-NF1, AC-NF2.
  - Depends on: TASK-046, TASK-052

- [x] **TASK-054** [M] Optimizar únicamente los cuellos medidos
  - Files: máximo dos archivos de producción identificados por TASK-053 y
    `specs/001-shell-y-ciclo-de-vida/decision-log.md`
  - Registra medición antes/después; no cambia contratos.
  - Depends on: TASK-053
  - Satisfies: AC-NF1, AC-NF2.

- [x] **TASK-055** [M] Crear prueba de 30 descargas concurrentes
  - Files: `tests/OpenFolder.IntegrationTests/Performance/ConcurrentDownloadsTests.cs`
  - Tests: AC-NF3.
  - Depends on: TASK-049, TASK-054

## 8. Enmienda 1 — perfiles de red Público y Privado

- [x] **TASK-058** [S] Propagar la enmienda a especificación, plan y modelo
  - Files: `spec.md`, `plan.md`, `data-model.md`
  - Depends on: aprobación de impacto del 2026-08-04
  - Satisfies: AC-13 y AC-E6 v1.1.0.

- [x] **TASK-059** [S] Bloquear contratos v1.1.0 enmendados
  - Files: `contracts/network-addressing.md`,
    `contracts/engine-lifecycle.md`, `contracts/hfs-config.md`
  - Depends on: TASK-058
  - Satisfies: contrato Público/Privado sin modificar firewall o router.

- [x] **TASK-060** [S] Registrar tareas y decisión de la enmienda
  - Files: `tasks.md`, `decision-log.md`
  - Depends on: TASK-059

- [x] **TASK-061** [S] Escribir pruebas de selección del perfil Público
  - Files: `tests/OpenFolder.Core.Tests/Networking/NetworkSelectionTests.cs`
  - Tests: AC-13, AC-E6.
  - Depends on: TASK-060

- [x] **TASK-062** [S] Admitir perfiles Público y Privado elegibles
  - Files: `src/OpenFolder.Core/Networking/NetworkSelection.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-061
  - Satisfies: AC-13, AC-E6.

- [x] **TASK-063** [S] Escribir pruebas de advertencia de perfil Público
  - Files: `tests/OpenFolder.IntegrationTests/App/BootstrapCoordinatorTests.cs`
  - Tests: AC-13.
  - Depends on: TASK-062

- [x] **TASK-064** [M] Implementar advertencia local de perfil Público
  - Files: `src/OpenFolder.App/Bootstrap/BootstrapCoordinator.cs`,
    `src/OpenFolder.App/App.xaml.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-063
  - Satisfies: AC-13.

- [x] **TASK-065** [S] Escribir prueba del texto sin red compatible
  - Files: `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`
  - Tests: AC-E6.
  - Depends on: TASK-060

- [x] **TASK-066** [S] Actualizar el texto visible de red incompatible
  - Files: `src/OpenFolder.App/Presentation/UiText.cs`
  - Depends on: TASK-065
  - Satisfies: AC-E6.

- [x] **TASK-067** [M] Validar suite y smoke test sobre perfil Público
  - Files: `specs/001-shell-y-ciclo-de-vida/acceptance-results.md`
  - Depends on: TASK-064, TASK-066, TASK-070
  - Satisfies: evidencia automatizada y local de AC-13/AC-E6.

- [x] **TASK-068** [S] Republicar el portable enmendado
  - Files: artefactos ignorados bajo `artifacts/human-test/`
  - Depends on: TASK-067

- [x] **TASK-069** [S] Escribir prueba del perfil nativo de Windows
  - Files:
    `tests/OpenFolder.IntegrationTests/Windows/WindowsNetworkInventoryTests.cs`
  - Tests: AC-13; evita que una interfaz física conectada quede `Unknown`.
  - Depends on: TASK-060

- [x] **TASK-070** [M] Corregir interoperabilidad con Network List Manager
  - Files:
    `src/OpenFolder.App/Windows/Networking/NetworkProfileInterop.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-069
  - Satisfies: AC-13 en el inventario real de Windows.

- [x] **TASK-071** [M] Verificar el registro nativo del alias mDNS
  - Files:
    `tests/OpenFolder.IntegrationTests/Windows/WindowsMdnsPublisherTests.cs`
  - Tests: AC-7 y AC-8; Windows debe confirmar registro y desregistro.
  - Depends on: TASK-038

- [x] **TASK-072** [M] Construir la instancia mDNS con la API oficial
  - Files:
    `src/OpenFolder.App/Windows/Networking/DnsServiceInterop.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-071
  - Satisfies: contrato nativo de AC-7 y AC-8; la resolución física permanece
    en la matriz manual por depender también del cliente y la LAN.

## 9. Enmienda 2 — dirección automática por nombre del equipo

- [x] **TASK-073** [S] Propagar la dirección del equipo a spec, plan y modelo
  - Files: `spec.md`, `plan.md`, `data-model.md`
  - Depends on: aprobación de impacto del 2026-08-04
  - Satisfies: AC-7 y AC-E11 v1.2.0.

- [x] **TASK-074** [S] Bloquear el contrato de dirección del equipo
  - Files: `contracts/network-addressing.md`
  - Depends on: TASK-073
  - Satisfies: URI automática sin persistencia ni cambios de red.

- [x] **TASK-075** [S] Registrar tareas y decisión de la enmienda
  - Files: `tasks.md`, `decision-log.md`
  - Depends on: TASK-074

- [x] **TASK-076** [S] Escribir pruebas del constructor de hostname
  - Files:
    `tests/OpenFolder.Core.Tests/Networking/ComputerNameAddressTests.cs`
  - Tests: AC-7 y AC-E11.
  - Depends on: TASK-075

- [x] **TASK-077** [S] Implementar la dirección automática del equipo
  - Files:
    `src/OpenFolder.Core/Networking/ComputerNameAddress.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-076
  - Satisfies: AC-7 y AC-E11.

- [x] **TASK-078** [M] Escribir pruebas del snapshot y ViewModel
  - Files: `tests/OpenFolder.Core.Tests/Runtime/RuntimeSnapshotTests.cs`,
    `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`
  - Tests: AC-7 y AC-E11.
  - Depends on: TASK-077

- [x] **TASK-079** [M] Exponer la dirección del equipo en el modelo de UI
  - Files: `src/OpenFolder.Core/Runtime/RuntimeSnapshot.cs`,
    `src/OpenFolder.App/Presentation/MainViewModel.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-078
  - Satisfies: AC-7 y AC-E11.

- [x] **TASK-080** [M] Escribir pruebas de composición del hostname
  - Files:
    `tests/OpenFolder.IntegrationTests/App/BootstrapCoordinatorTests.cs`,
    `tests/OpenFolder.IntegrationTests/E2E/NetworkRecoveryE2ETests.cs`
  - Tests: AC-7 en inicio y reconciliación.
  - Depends on: TASK-079

- [x] **TASK-081** [M] Integrar el hostname en inicio y cambios de red
  - Files: `src/OpenFolder.App/Bootstrap/BootstrapCoordinator.cs`,
    `src/OpenFolder.App/Bootstrap/NetworkReconciler.cs`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-080
  - Satisfies: AC-7 durante todo el ciclo de vida.

- [x] **TASK-082** [S] Escribir prueba visual de dirección no editable
  - Files: `tests/OpenFolder.IntegrationTests/App/MainWindowTests.cs`
  - Tests: AC-7.
  - Depends on: TASK-081

- [x] **TASK-083** [S] Mostrar la dirección del equipo en la ventana
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml`
  - Contract: `contracts/network-addressing.md`
  - Depends on: TASK-082
  - Satisfies: AC-7.

- [x] **TASK-084** [M] Validar y republicar el portable con hostname
  - Files: `acceptance-results.md` y artefactos ignorados bajo
    `artifacts/human-test/`
  - Depends on: TASK-072, TASK-083
  - Satisfies: evidencia local de AC-7 y AC-E11.

- [x] **TASK-085** [S] Escribir prueba de detección de conflicto de nombres
  - Files: `tests/OpenFolder.IntegrationTests/App/MainWindowTests.cs`
  - Tests: AC-15.
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-084
  - Regression 2026-08-04: la prueba manual del recorrido humano encontró que
    `CopyPathsAsync` nunca detectaba conflictos de nombre y usaba siempre
    `CopyConflictPolicy.KeepBoth` en silencio, sin ofrecer el diálogo exigido
    por AC-15.

- [x] **TASK-086** [S] Mostrar diálogo de conflicto con Cancelar como predeterminado
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml.cs`
  - Contract: `contracts/file-operations.md`
  - Depends on: TASK-085
  - Satisfies: AC-15.

- [x] **TASK-056** [S] Documentar matriz manual y resultados de aceptación
  - Files: `specs/001-shell-y-ciclo-de-vida/acceptance-results.md`
  - Registra Windows 10/11, navegadores de tablets, alias/IP y AC-1 a AC-NF3.
  - Depends on: TASK-068
  - Satisfies: evidencia manual de las historias primaria y secundarias.

- [x] **TASK-057** [S] Ejecutar auditoría final de drift y trazabilidad
  - Files: `specs/001-shell-y-ciclo-de-vida/traceability.md`
  - Comprueba cada MUST contra prueba, implementación, contrato y resultado.
  - Depends on: TASK-056
  - Satisfies: Gate 5 documental; no implementa funcionalidad.

## 10. Enmienda 3 — visualización local del código QR

- [x] **TASK-087** [S] Propagar la Enmienda 3 a especificación, plan y modelo
  - Files: `spec.md`, `plan.md`, `data-model.md`
  - Depends on: aprobación de impacto del 2026-08-05
  - Satisfies: AC-17 [MUST] y alineación con Gate 2.
  - Nota: el código de generación existía antes de la enmienda (drift
    documentado en `traceability.md`); esta tarea formaliza el alcance, no
    introduce la dependencia por primera vez.

- [x] **TASK-088** [S] Registrar la decisión de la Enmienda 3
  - Files: `decision-log.md`
  - Depends on: TASK-087
  - Satisfies: rastro de la decisión tomada y de la justificación de la
    dependencia única añadida (`QRCoder` 1.8.0 MIT).

- [x] **TASK-089** [S] Anadir las tareas de la Enmienda 3 a `tasks.md`
  - Files: `tasks.md`
  - Depends on: TASK-088
  - Satisfies: estructura Gate 3 para los pasos restantes (test-first,
    implementación, validación, republicación, trazabilidad).

- [x] **TASK-090** [S] [P] Escribir pruebas del marcador visible y la etiqueta
  - Files: `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`,
    `tests/OpenFolder.Core.Tests/Presentation/QrCodeImageFactoryTests.cs`,
    `tests/OpenFolder.Core.Tests/Presentation/UiTextTests.cs`
  - Tests: AC-17. Verifica que `IsQrCodeUnavailable` se activa cuando falla
    la generación, que `IsQrCodeVisible` lo desactiva, que el texto
    "Código QR" proviene de `UiText.QrLabel` y que el marcador
    "QR no disponible" proviene de `UiText.QrUnavailable`.
  - Contract: ninguno LOCKED modificado.
  - Implementación parcial en commit `2103695` (ViewModel y factorías);
    tests de `UiText` añadidos al cerrar la tarea tras TASK-091.
  - Depends on: TASK-089

- [x] **TASK-091** [S] Anadir textos visibles del código QR a `UiText`
  - Files: `src/OpenFolder.App/Presentation/UiText.cs`
  - Anade funciones `QrLabel()` y `QrUnavailable()` en espanol. No modifica
    textos existentes ni cambia el contrato de errores.
  - Implementado en commit `5a1a8bb`; la actualización de `tasks.md` se
    difiere hasta el cierre conjunto de TASK-090..093.
  - Depends on: TASK-090

- [x] **TASK-092** [S] Render visible del marcador y la etiqueta centrada
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml`
  - Reemplaza el literal "Escanéalo con la tablet" por el binding a
    `UiText.QrLabel` y anade el `TextBlock` marcador ligado a
    `IsQrCodeUnavailable`. Mantiene el comportamiento de `IsQrCodeVisible`.
  - Implementado en commit `5e39715`.
  - Depends on: TASK-091

- [x] **TASK-093** [M] Completar el refactor de `MainViewModel` para QR
  - Files: `src/OpenFolder.App/Presentation/MainViewModel.cs`
  - Introduce `ResolveQrCodeAddress`, `CreateQrCodeImage`, `IsQrCodeUnavailable`,
    memoización del `QrCodeImage` por snapshot y notificaciones de los bindings.
    Garantiza que la excepción del generador se convierte en `null` y activa el
    marcador sin lanzar.
  - Implementado en commit `7b7b6a2`.
  - Depends on: TASK-090

- [x] **TASK-094** [S] Validar la suite completa y republicar el portable
  - Files: artefactos ignorados bajo `artifacts/human-test/`
  - `dotnet.exe build OpenFolder.sln` y `dotnet.exe test OpenFolder.sln` en
    verde; republica el portable autocontenido win-x64.
  - Depends on: TASK-091, TASK-092, TASK-093
  - Ejecutado en esta sesión con SDK .NET 10.0.302 x64 (build sin warnings,
    173 unit + 33 integration + 2 omitidos). Portable regenerado en
    `artifacts/human-test/open-folder/OpenFolder.exe` y reempaquetado en
    `artifacts/human-test/OpenFolder-win-x64.zip`. La verificación humana
    del QR se registra en `acceptance-results.md` cuando se complete
    TASK-110.

- [x] **TASK-095** [S] Actualizar trazabilidad y matriz de aceptación
  - Files: `specs/001-shell-y-ciclo-de-vida/traceability.md`,
    `specs/001-shell-y-ciclo-de-vida/acceptance-results.md`
  - Anade la entrada de AC-17 con su prueba, implementación, contrato y
    resultado; refresca el resumen (32/32 MUST) tras la Enmienda 3.
  - La verificación humana del QR queda condicionada a TASK-094 y se
    documenta explícitamente como pendiente de republicación.
  - Depends on: TASK-091, TASK-092, TASK-093

## 11. Enmienda 4 — mDNS con nombre real del equipo

- [x] **TASK-096** [S] Propagar la Enmienda 4 a especificación, plan y modelo
  - Files: `spec.md`, `plan.md`, `data-model.md`
  - Depends on: aprobación de impacto del 2026-08-05
  - Satisfies: nueva semántica de AC-7, AC-X4 (WONT explícito del editor
    de alias), campo `mdnsAddress` en el `RuntimeSnapshot` y registro
    formal del campo `alias` como heredado en `AppSettings`.

- [x] **TASK-097** [S] Reabrir el contrato de red (LOCKED v1.3.0)
  - Files: `contracts/network-addressing.md`
  - Renombra `PublishAlias` por `PublishHostName`, fija
    `hostName = <computername>.local` e instancia
    `Open Folder-<computername>._http._tcp.local`. Elimina `alias:` del
    `AddressSet` y anade la entrada `mdns:`.
  - Depends on: TASK-096

- [x] **TASK-098** [S] Registrar la decisión de la Enmienda 4
  - Files: `decision-log.md`
  - Documenta la causa raíz (respondedor nativo solo contesta `A` para el
    nombre real), las consecuencias para el alias y los motivos para no
    introducir dependencias adicionales.
  - Depends on: TASK-097

- [x] **TASK-099** [S] Anadir tareas de implementación y cierre al plan
  - Files: `tasks.md`
  - Lista las tareas test-first pendientes (TASK-100..) que daran cuerpo
    a la Enmienda 4: tests + cambios en
    `WindowsMdnsPublisher`/`DnsServiceInterop`,
    `BootstrapCoordinator`, `NetworkReconciler`, `MainViewModel`,
    `MainWindow.xaml`, `RuntimeSnapshot` y `AppSettings`. Implementación
    pendiente de priorización con el responsable; esta tarea solo
    registra la estructura y la dependencia.
  - Depends on: TASK-098

- [x] **TASK-100** [S] Tests del publicador mDNS con nombre del equipo
  - Files: `tests/OpenFolder.IntegrationTests/Windows/WindowsMdnsPublisherTests.cs`
  - Tests: el `hostName` pasado a `DnsServiceConstructInstance` es
    `<computername>.local`; el nombre de instancia es
    `Open Folder-<computername>`; un alias pasado por error en el
    settings es rechazado antes de invocar la API nativa.
  - Depends on: TASK-099

- [x] **TASK-101** [M] `WindowsMdnsPublisher` y `DnsServiceInterop`
    publican con el nombre del equipo
  - Files: `src/OpenFolder.App/Windows/Networking/WindowsMdnsPublisher.cs`,
    `src/OpenFolder.App/Windows/Networking/DnsServiceInterop.cs`
  - Cambia la firma de `PublishAsync` para aceptar
    `Environment.MachineName` y construir la instancia con
    `Open Folder-<computername>._http._tcp.local` y `hostname`
    `<computername>.local`. Mantiene el semaforo `Published`,
    `PartiallyAvailable`, `Unavailable`. No introduce código nativo
    nuevo.
  - Depends on: TASK-100

- [x] **TASK-102** [S] Tests del `RuntimeSnapshot` con `mdnsAddress`
  - Files: `tests/OpenFolder.Core.Tests/Runtime/RuntimeSnapshotTests.cs`
  - Tests: el factory `Sharing(mdnsAddress, primary, alternatives,
    aliasStatus, computer)` exige `mdnsAddress` cuando
    `AliasStatus.Published`; `AliasAddress` queda `null` siempre; AC-E11
    sigue garantizando la omisión del campo de equipo cuando el
    nombre no es utilizable.
  - Depends on: TASK-101

- [x] **TASK-103** [M] `RuntimeSnapshot` anade `mdnsAddress` y reordena
    el factory
  - Files: `src/OpenFolder.Core/Runtime/RuntimeSnapshot.cs`
  - Introduce la propiedad `MdnsAddress` (Uri?) y renombra el
    parámetro `aliasAddress` del factory `Sharing(...)` por
    `mdnsAddress`. Mantiene `AliasAddress` como propiedad pública
    siempre `null` para no romper consumidores existentes.
  - Depends on: TASK-102

- [x] **TASK-104** [S] Tests de propagación de `MdnsAddress` en arranque
    y reconciliación
  - Files:
    `tests/OpenFolder.IntegrationTests/App/BootstrapCoordinatorTests.cs`,
    `tests/OpenFolder.IntegrationTests/E2E/NetworkRecoveryE2ETests.cs`
  - Tests: el snapshot resultante expone `MdnsAddress` cuando el
    publicador confirma el registro; un cambio de red invalida el campo
    hasta nueva confirmación.
  - Depends on: TASK-103

- [x] **TASK-105** [M] `BootstrapCoordinator` y `NetworkReconciler`
    propagan `MdnsAddress`
  - Files: `src/OpenFolder.App/Bootstrap/BootstrapCoordinator.cs`,
    `src/OpenFolder.App/Bootstrap/NetworkReconciler.cs`
  - Reemplaza el cableado con `alias` por uno que recupere
    `MdnsAddress` del resultado de `publishHostName` y lo entregue al
    `RuntimeSnapshot`. Conserva el `updateAlias` como no-op que solo
    conserva el valor en preferencias para compatibilidad.
  - Depends on: TASK-104

- [x] **TASK-106** [S] Tests del ViewModel sin editor de alias
  - Files: `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`
  - Tests: `MdnsAddress` se expone cuando `AliasStatus.Published`;
    `AliasAddress` siempre es `null` tras la Enmienda 4; no existe
    `EditableAlias` ni `SaveAliasAsync` accesibles al consumidor. Borra
    los tests que cubrían el alias editable y crea los equivalentes
    para `MdnsAddress` y la dirección por IP principal.
  - Depends on: TASK-103

- [~] **TASK-107** [M] `MainViewModel` y `App.xaml.cs` retiran el
    editor de alias — **SUPERSEDIDA por la Enmienda 5**
  - Files: `src/OpenFolder.App/Presentation/MainViewModel.cs`,
    `src/OpenFolder.App/App.xaml.cs`
  - La Enmienda 5 devuelve el alias editable y publicado, por lo que la
    retirada del editor ya no procede. De esta tarea solo se conserva la
    adición de la propiedad `MdnsAddress`, que pasa a TASK-120. El trabajo
    sin confirmar en `MainViewModel.cs` se revierte allí.
  - Depends on: TASK-106

- [~] **TASK-108** [S] `MainWindow.xaml` oculta el editor y muestra
    `MdnsAddress` — **SUPERSEDIDA por la Enmienda 5**
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml`
  - El editor de alias permanece visible. La parte útil (mostrar
    `MdnsAddress` junto a las demás direcciones) pasa a TASK-121.
  - Depends on: TASK-107

- [x] **TASK-109** [M] Validar la suite y republicar el portable
    enmendado
  - Files: artefactos ignorados bajo `artifacts/human-test/`,
    posible reejecución de `test-fresh-mdns.ps1` para registrar
    evidencia humana adicional.
  - `dotnet.exe build OpenFolder.sln` y `dotnet.exe test
    OpenFolder.sln` en verde; republica el portable autocontenido
    win-x64. Bloqueado si el SDK .NET 10 no esta disponible. Cubre el
    cierre conjunto de las Enmiendas 4 y 5.
  - Ejecutado en esta sesión con SDK .NET 10.0.302 x64 (misma corrida
    que TASK-094): suite 173 unit + 33 integration + 2 omitidos en
    verde, portable win-x64 republicado y zip reempaquetado. La
    evidencia humana adicional del responder propio queda registrada
    en `decision-log.md` (causa raíz medida y verificación positiva
    con tablet real, ver Enmienda 5, 2026-08-05).
  - Depends on: TASK-121

- [x] **TASK-110** [S] Reauditar trazabilidad y matriz de aceptación
  - Files: `specs/001-shell-y-ciclo-de-vida/traceability.md`,
    `specs/001-shell-y-ciclo-de-vida/acceptance-results.md`
  - Registra AC-18 y AC-19, la nueva semantica de AC-7 y AC-8, AC-X4
    como `[SUPERSEDED]`, el drift historico formalizado y el resultado
    de la republicación cuando se complete TASK-109.
  - Cerrada el 2026-08-10: la matriz contiene los 32 criterios `[MUST]`
    reales de `spec.md` v1.6.0 y AC-NF3 `[SHOULD]`; Gate 5 fue aprobado
    por Camilo Moreno.
  - Depends on: TASK-109

## Enmienda 5 — responder mDNS propio y regreso del alias

- [x] **TASK-111** [S] Tests del formato de mensajes mDNS
  - Files: `tests/OpenFolder.Core.Tests/Networking/MdnsMessageTests.cs`
  - Tests: parsear una consulta legacy (puerto origen != 5353) y una
    normal; extraer `QNAME`/`QTYPE`; ignorar respuestas entrantes
    (bit QR activo), nombres ajenos y tipos distintos de `A`/`ANY`;
    construir una respuesta `A` con TTL 10 s sin *cache-flush* para la
    legacy (repitiendo la sección Question y el identificador original)
    y TTL 120 s con *cache-flush* para la normal.
  - Depends on: TASK-106

- [x] **TASK-112** [M] `MdnsMessage` implementa parseo y construcción
  - Files: `src/OpenFolder.Core/Networking/MdnsMessage.cs`
  - Lógica pura sin E/S: `TryParseQuestion` y `BuildAnswer`. Valida
    longitudes antes de leer, rechaza etiquetas mayores de 63 bytes y
    paquetes truncados, y nunca lanza ante entrada malformada
    (constitución §5.7, entradas no confiables).
  - Depends on: TASK-111

- [x] **TASK-113** [S] Tests del ciclo de vida del responder
  - Files: `tests/OpenFolder.Core.Tests/Networking/MdnsResponderTests.cs`
  - Tests: responde por `<alias>.local` y `<computername>.local` y por
    nada más; `StartAsync` sobre un puerto ocupado devuelve
    `Unavailable`; `PartiallyActive` cuando solo una interfaz se activa;
    reiniciar con otro alias deja de responder por el anterior;
    `DisposeAsync` libera el socket.
  - Depends on: TASK-112

- [x] **TASK-114** [M] `MdnsResponder` atiende consultas
  - Files: `src/OpenFolder.Core/Networking/MdnsResponder.cs`
  - Socket UDP con `SO_REUSEADDR` y membresía a 224.0.0.251 por
    interfaz aprobada; bucle de recepción cancelable; unicast al puerto
    de origen para consultas legacy y multicast para las normales.
    Responde solo con IPv4 aprobadas y no registra el contenido de las
    consultas ni las direcciones de los clientes.
  - Depends on: TASK-113

- [x] **TASK-115** [S] Tests del snapshot con alias reactivado
  - Files: `tests/OpenFolder.Core.Tests/Runtime/RuntimeSnapshotTests.cs`
  - Tests: `Sharing` completa `aliasAddress` cuando el responder está
    `Active` y lo deja `null` con `PartiallyActive` o `Unavailable`;
    `aliasStatus` refleja el responder y no la publicación DNS-SD;
    `mdnsAddress` conserva su semántica de la Enmienda 4.
  - Depends on: TASK-114

- [x] **TASK-116** [M] `RuntimeSnapshot` reactiva `aliasAddress`
  - Files: `src/OpenFolder.Core/Runtime/RuntimeSnapshot.cs`
  - Deja de forzar `null` en `aliasAddress` y lo deriva del estado del
    responder. Mantiene inmutabilidad y las factorías nombradas.
  - Depends on: TASK-115

- [x] **TASK-117** [S] Tests de arranque y reconciliación con responder
  - Files: `tests/OpenFolder.Core.Tests/Runtime/NetworkReconcilerTests.cs`
  - Tests: el arranque activa el responder tras confirmar el grupo; un
    cambio de red o de alias lo reinicia con los nombres nuevos; un fallo
    del responder no impide compartir por IP (AC-19).
  - Depends on: TASK-116

- [x] **TASK-118** [M] `BootstrapCoordinator` y `NetworkReconciler`
    gobiernan el responder
  - Files: `src/OpenFolder.App/Bootstrap/BootstrapCoordinator.cs`,
    `src/OpenFolder.Core/Runtime/NetworkReconciler.cs`
  - Arranca y detiene el responder junto a la publicación DNS-SD, y
    propaga su estado al `RuntimeSnapshot`. Punto único de re-arranque.
  - Depends on: TASK-117

- [x] **TASK-119** [S] Tests del ViewModel con alias restaurado
  - Files: `tests/OpenFolder.Core.Tests/Presentation/MainViewModelTests.cs`
  - Tests: `AliasAddress` y `MdnsAddress` coexisten; `EditableAlias` y
    el guardado vuelven a existir; un alias inválido conserva el
    anterior y muestra el mensaje en español (AC-E2).
  - Depends on: TASK-118

- [x] **TASK-120** [M] `MainViewModel` y `App.xaml.cs` restauran el alias
  - Files: `src/OpenFolder.App/Presentation/MainViewModel.cs`,
    `src/OpenFolder.App/App.xaml.cs`
  - Revierte el trabajo sin confirmar de TASK-107 conservando la
    propiedad `MdnsAddress`, y vuelve a conectar `updateAlias` al
    reinicio del responder.
  - Depends on: TASK-119

- [x] **TASK-121** [S] `MainWindow.xaml` muestra alias y `MdnsAddress`
  - Files: `src/OpenFolder.App/Presentation/MainWindow.xaml`
  - Conserva el editor de alias y añade el bloque de `MdnsAddress` con
    su acción de copiar, sin ocultar la IP de respaldo.
  - Depends on: TASK-120

## Grafo resumido

```text
001 -> 002 -> 003 -> 004 -> 005 -> 006 -> 007
007 -> {008,012,014,024,033}
008 -> 009 -> 010 -> 011
012 -> 013
014 -> 015 -> {016,018,020}
016 -> 017
018 -> 019
020 -> 021 -> 022 -> 023
024 -> 025 -> 026 -> 027 -> 028 -> 029 -> 030 -> 031 -> 032
033 -> 034 -> {035,037}
035 -> 036
037 -> 038
{030,032,034} -> 039 -> 040
{011,013,032,036,038,040} -> 041 -> 042
{013,017,019,021,040} -> 043 -> 044 -> 045 -> 046
{042,046} -> 047 -> 048
040 -> 049 -> 050
{038,040,048} -> 051 -> 052
{046,052} -> 053 -> 054
{049,054} -> 055 -> 058 -> 059 -> 060
060 -> 061 -> 062 -> 063 -> 064
060 -> 065 -> 066
060 -> 069 -> 070
{064,066,070} -> 067 -> 068 -> 056 -> 057
073 -> 074 -> 075 -> 076 -> 077 -> 078 -> 079
079 -> 080 -> 081 -> 082 -> 083
{072,083} -> 084 -> 056
087 -> 088 -> 089 -> 090
091 -> 092 -> 093 -> 094
093 -> 095
096 -> 097 -> 098 -> 099
100 -> 101 -> 102 -> 103
103 -> 104 -> 105
103 -> 106 -> 107 -> 108 -> 109 -> 110
```

## Gate 3

- [x] Las tareas caben en una sesión de implementación.
- [x] Las pruebas preceden a cada implementación de comportamiento.
- [x] Ninguna tarea declara más de tres archivos.
- [x] Cada prueba referencia AC concretos.
- [x] Cada implementación referencia contratos y AC.
- [x] Las dependencias forman un DAG.
- [x] Las tareas `[P]` no comparten archivos de escritura.
- [x] Aprobado por el responsable del proyecto el 2026-08-03.

## Change history

### 1.13.0 — 2026-08-10

- TASK-110 cerrada tras reauditar la matriz contra `spec.md` v1.6.0.
- Corregido el conteo documental a 32/32 `[MUST]` + 1/1 `[SHOULD]`.
- Gate 5 aprobado por Camilo Moreno.

### 1.10.0 — 2026-08-05

- Cierre de TASK-094 con SDK .NET 10.0.302 x64: `dotnet build` sin
  warnings, suite en verde (173 unit + 33 integration + 2 omitidos) y
  portable win-x64 republicado.
- Cierre de TASK-090..093 (Enmienda 3) en `tasks.md`.

### 1.11.0 — 2026-08-05

- Cierre en `tasks.md` de TASK-090..093 (implementación Enmienda 3).
- Anadido `tests/OpenFolder.Core.Tests/Presentation/UiTextTests.cs`
  cubriendo `UiText.QrLabel` y `UiText.QrUnavailable`; las pruebas del
  ViewModel y de las factorías ya existían en commits previos.
- TASK-094 (republicación portable post-Enmienda 3) y TASK-109/110
  (cierre conjunto Enmiendas 4 y 5) siguen pendientes del SDK .NET 10.

### 1.12.0 — 2026-08-05

- Cierre de TASK-109 (republicación conjunta de Enmiendas 4 y 5) con el
  mismo SDK .NET 10.0.302 x64: el cambio se limita al checkbox y a la
  nota de evidencia en `tasks.md`; el artefacto portable ya está
  actualizado y la trazabilidad humana del responder propio se registra
  en `decision-log.md` (Enmienda 5, 2026-08-05).

### 1.8.0 — 2026-08-05

- Enmienda 3 aprobada: visualización local del código QR de la dirección IP
  principal mientras el servicio está compartiendo.
- Se anaden tareas para Gate 2 (TASK-087/088/089), implementación test-first
  (TASK-090/091/092/093) y cierre (TASK-094/095).
- Unica dependencia de produccion introducida: `QRCoder` 1.8.0 (MIT).

### 1.9.0 — 2026-08-05

- Enmienda 4 aprobada: publicación DNS-SD/mDNS con el nombre real del equipo.
- Se reabre el contrato `network-addressing.md` LOCKED y se anaden tareas
  para Gate 2 (TASK-096/097/098/099). Las tareas de implementación
  test-first se reservan como TASK-100..TASK-110 con prioridad a
  coordinar con el responsable antes de empezar.
- Sin nuevas dependencias ni cambios de firewall/router.

### 1.7.0 — 2026-08-04

- TASK-056 completada: matriz manual y `acceptance-results.md` actualizados
  con el recorrido humano completo (AC-1 a AC-16, AC-E3).
- TASK-057 completada: auditoría de trazabilidad en
  `specs/001-shell-y-ciclo-de-vida/traceability.md`. 30/30 `MUST` y 1/1
  `SHOULD` con prueba, implementación, contrato y evidencia; un drift
  encontrado y resuelto (AC-15); ningún contrato `LOCKED` modificado.
  Pendiente solo la aprobación del responsable del proyecto.

### 1.6.0 — 2026-08-04

- TASK-085/086 añadidas: la prueba manual del recorrido humano encontró que
  AC-15 (diálogo de conflicto de nombres) nunca se mostraba — `CopyPathsAsync`
  aplicaba siempre `KeepBoth` en silencio. Corrección con prueba primero
  (`HasNameConflict`) y luego implementación del diálogo con `Cancelar` como
  predeterminado, sin cambios de contrato ni de alcance.

### 1.5.0 — 2026-08-04

- Enmienda 2 aprobada: dirección automática y no editable basada en el nombre
  del equipo, siempre adicional a la IP y al alias disponible.
- Se añadieron tareas test-first para construcción, modelo, composición, UI y
  republicación.

### 1.4.0 — 2026-08-04

- Enmienda 1 aprobada por el responsable: perfiles Windows `Public` y `Private`
  son elegibles bajo los mismos controles RFC1918, interfaz física y gateway.
- Se añadieron tareas test-first para selección, advertencia, texto visible,
  validación y republicación.

### 1.3.0 — 2026-08-03

- Enmienda preaprobada por el responsable: se añadió TASK-006 para declarar
  explícitamente la paralelización exigida por MSTest 4.
- Unitarias paralelas por método; integración serial para aislar recursos del
  sistema. Las tareas posteriores y el DAG se renumeraron.

### 1.2.0 — 2026-08-03

- Enmienda aprobada: se añadió TASK-004 para excluir artefactos generados de
  Git antes de continuar con los proyectos de pruebas.
- Las tareas posteriores se renumeraron y el DAG se actualizó; no cambiaron
  requisitos, arquitectura, modelo ni contratos.

### 1.1.0 — 2026-08-03

- Enmienda aprobada: se añadió TASK-003 para crear `App.xaml` y
  `App.xaml.cs`, necesarios para compilar WPF sin abrir prematuramente la
  ventana principal.
- Las tareas posteriores se renumeraron y el DAG se actualizó; ningún contrato,
  criterio, componente o entidad cambió.
- El SDK .NET 10.0.302 x64 ya está disponible para validar la implementación.

### 1.0.0 — 2026-08-03

- Gate 3 aprobado por el responsable del proyecto.
- TASK-001 completada con la solución vacía y reglas comunes para .NET 10,
  C# 14, Windows x64, nullable y analizadores estrictos.
- La validación con `dotnet` queda pendiente de disponer del SDK .NET 10; el
  equipo solo tiene instalado el runtime .NET 8.

## Legend

- `[S]`: menos de una hora.
- `[M]`: entre una y tres horas; alcance limitado a una sesión.
- `[P]`: paralelizable cuando sus dependencias estén completas.




