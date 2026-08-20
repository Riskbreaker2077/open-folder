# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Antes de tocar código

Este repositorio funciona bajo Spec-Driven Development estricto. Lee
`constitution.md` y `AGENTS.md` antes de cualquier tarea; para trabajo sobre una
feature, lee también `specs/<NNN-feature>/spec.md`, `plan.md`, `data-model.md`,
`contracts/` y `tasks.md`.

Jerarquía de autoridad (si un nivel inferior contradice a uno superior, detén el
trabajo y reporta el conflicto en lugar de "arreglar" el documento superior):

`constitution.md` → `spec.md` → `plan.md`/`data-model.md` → `contracts/` →
`tasks.md` → implementación

Reglas operativas que afectan cada cambio:

- Prueba primero, luego implementación: son tareas y commits separados
  (el historial alterna `test:` → `feat:`/`fix:`).
- Una tarea = un commit, modifica como máximo tres archivos, e incluye la
  actualización del checkbox en `tasks.md`.
- Los contratos marcados `LOCKED` no se modifican durante la implementación; un
  cambio de requisito exige enmienda con análisis de impacto y se propaga
  `spec → plan → contracts/data-model → tasks → código`.
- No hacer push ni publicar releases sin solicitud explícita.

## Comandos

El target es `net10.0-windows` con WPF: **no compila con el `dotnet` de Linux**.
Desde WSL se usa el SDK de Windows (`dotnet.exe` ya está en el PATH).

```bash
dotnet.exe build OpenFolder.sln                      # compila (warnings = errores)
dotnet.exe test  OpenFolder.sln                      # suite completa
dotnet.exe test  tests/OpenFolder.Core.Tests/OpenFolder.Core.Tests.csproj
dotnet.exe test  --filter "FullyQualifiedName~PathConfinementTests"
dotnet.exe test  --filter "Name=BuildComposesComputerNameAddress"
```

Pruebas de rendimiento (excluidas por defecto; sin la variable devuelven
`Inconclusive`):

```bash
OPEN_FOLDER_RUN_PERFORMANCE=1 dotnet.exe test --filter "TestCategory=Performance"
```

Republicar el portable autocontenido para prueba humana (obligatorio cuando una
tarea cambia el comportamiento visible; el paquete vive en `artifacts/`, que está
en `.gitignore` salvo el zip publicado):

```bash
dotnet.exe publish src/OpenFolder.App/OpenFolder.App.csproj \
  --configuration Release --runtime win-x64 --self-contained true \
  --output artifacts/human-test/open-folder
```

## Arquitectura

Aplicación WPF que comparte una carpeta en LAN reutilizando **HFS 3.2.2 como
proceso hijo** (`engines/hfs/hfs.exe`, fijado y verificado por checksum en
`engines/hfs/manifest.json`). Nunca HFS 2.

- **`OpenFolder.Core`** — lógica pura y comprobable, sin dependencias de WPF ni
  P/Invoke: `Engine/` (manifest, integridad, lease, config y proceso HFS,
  health probe, recuperación de huérfanos), `Files/` (catálogo, copia, mutación,
  confinamiento de rutas), `Networking/` (selección de interfaz, puerto,
  dirección por nombre de equipo), `Runtime/` (snapshot + máquina de estados),
  `Settings/` (carga/validación/guardado atómico).
- **`OpenFolder.App`** — composición, UI e interop Windows: `Bootstrap/`
  (arranque y ciclo de vida), `Presentation/` (MainWindow/MainViewModel/UiText),
  `Windows/` (P/Invoke: `dnsapi.dll` para mDNS, Network List Manager para
  perfiles de red, shell API para la Papelera).

Flujo de arranque (`App.xaml.cs` → `BootstrapCoordinator`): instancia única →
settings → recuperación de lease huérfano → snapshot de red → `EngineGroup.StartAsync`
→ publicación mDNS del alias → construcción del `MainViewModel`. La ventana
principal **no se crea** si el motor no arrancó: se muestra `FatalErrorDialog`.

Conceptos que no son evidentes leyendo un solo archivo:

- **Una instancia HFS por interfaz aprobada.** `EngineGroup` selecciona un puerto
  común a todas las IPv4 aprobadas y lanza un proceso HFS enlazado a cada una,
  con la misma raíz. Si cualquier miembro falla el health check, hace rollback
  completo del grupo.
- **Lease de motor** (`%LOCALAPPDATA%/OpenFolder/runtime/engine-lease.json`):
  registra PID, hora de inicio, ruta del ejecutable y checksum. Al arrancar,
  `OrphanRecovery` mata procesos HFS anteriores solo si puede probar propiedad;
  si no puede, el arranque falla con `Engine.OwnershipUnverified` en vez de
  matar procesos ajenos.
- **`RuntimeStateMachine`** valida explícitamente las transiciones permitidas
  (`Starting`/`Sharing`/`Stopped`/`NoPrivateNetwork`/`Error`); una transición no
  listada lanza. `RuntimeSnapshot` es el único vehículo de estado hacia la UI.
- **`NetworkReconciler`** es el punto único de re-arranque: cambios de red
  (evento de `WindowsNetworkInventory`), cambio de alias, toggle manual y el
  health check cada 2 s pasan todos por él, y empujan el snapshot resultante al
  ViewModel vía `Dispatcher`.
- **Sin framework MVVM, sin contenedor DI, sin logger, sin librería mDNS.** La
  composición es explícita en `App.xaml.cs` y las dependencias se inyectan como
  delegados (`Func<...>`) para que los coordinadores sean testeables sin Windows.
  No introducir dependencias nuevas sin justificarlas en el plan.
- **Códigos de fallo como constantes** (`EngineFailureCode`, `"Engine.Missing"`,
  `"Network.InterfaceNotApproved"`, …) que viajan en el snapshot y se traducen a
  español recién en `UiText`. No propagar excepciones ni detalles internos hacia
  la UI ni hacia clientes remotos.
- **`PathConfinement`** canonicaliza y valida toda ruta contra la raíz
  compartida (rechaza `..`, rutas absolutas, nombres reservados, enlaces que
  escapan). Toda operación de archivos pasa por ahí.

## Convenciones de código

- `TreatWarningsAsErrors`, analizadores y `EnforceCodeStyleInBuild` están activos
  en `Directory.Build.props`: una advertencia rompe el build.
- Identificadores y comentarios en inglés; **todo texto visible al usuario en
  español** y centralizado en `UiText` cuando sea estado o error.
- Campos privados en `camelCase` **sin** prefijo `_`, referenciados con `this.`
  en constructores (así está todo el código actual, aunque `constitution.md` §7
  mencione el prefijo; sigue el código existente).
- `async void` solo en manejadores de eventos WPF.
- Validación de argumentos con `ArgumentNullException.ThrowIfNull` /
  `ArgumentException.ThrowIfNullOrWhiteSpace` al inicio de constructores y
  métodos públicos.
- Resultados como `record` inmutables con factorías nombradas
  (`RuntimeSnapshot.Sharing(...)`, `EngineGroupResult.Failed(...)`) en lugar de
  excepciones para flujos esperados.

## Pruebas

- MSTest 4.0.2; ambos proyectos declaran `[assembly: DoNotParallelize]` porque
  abren puertos, procesos y directorios reales.
- `OpenFolder.Core.Tests` cubre lógica y también el `MainViewModel` (por eso
  tiene `UseWPF` y referencia a `OpenFolder.App`).
- `OpenFolder.IntegrationTests` **lanza `hfs.exe` de verdad** vía `HfsFixture`
  (loopback, puerto libre, carpeta temporal) y ejercita mDNS, Papelera y
  perfiles de red de Windows: requiere ejecutarse en Windows real.

## Límites de seguridad no negociables

Escuchar solo en interfaces locales aprobadas; nada de port forwarding, UPnP ni
túneles. Los estudiantes son de solo lectura (ni subida, ni renombrado, ni
borrado remoto). No servir fuera de la raíz compartida. No registrar rutas
completas, nombres sensibles, credenciales ni contenido. Sin telemetría ni
conexiones salientes requeridas. Sin plugins de HFS.
