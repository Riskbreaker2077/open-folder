# Plan técnico: ventana inicial y ciclo de vida

Status: Approved — Gate 2 passed; amendments 1–4 approved
Version: 1.4.0
Last updated: 2026-08-05

## Spec reference

Implements: `specs/001-shell-y-ciclo-de-vida/spec.md` v1.2.0

## Architecture overview

Una aplicación WPF coordina configuración, archivos, red y un grupo interno de
procesos HFS 3. La lógica comprobable vive en `OpenFolder.Core`; la composición,
la UI y la interoperabilidad con Windows viven en `OpenFolder.App`. Cada
interfaz local aprobada (`Private` o `Public`) obtiene una instancia HFS
enlazada exclusivamente a su IPv4, con la misma raíz y puerto. El bootstrap no crea la ventana principal
hasta verificar el motor; la única excepción funcional es el estado explícito
`Sin red local compatible`, después de verificar una instancia diagnóstica HFS enlazada
solo a loopback y sin anunciarla.

## Estructura prevista

```text
/
├── OpenFolder.sln
├── Directory.Build.props
├── engines/hfs/
│   ├── manifest.json
│   ├── LICENSE.txt
│   └── hfs.exe
├── src/
│   ├── OpenFolder.Core/
│   └── OpenFolder.App/
└── tests/
    ├── OpenFolder.Core.Tests/
    └── OpenFolder.IntegrationTests/
```

## Components

### BootstrapCoordinator

- Responsibility: instancia única, preferencias, advertencias HTTP y de perfil
  `Public`, recuperación de huérfanos, arranque y decisión de mostrar UI o diálogo fatal.
- Location: `src/OpenFolder.App/Bootstrap/`
- Inputs: settings, manifest, red, carpeta y lease.
- Outputs: `RuntimeSnapshot` inicial o error fatal.
- AC coverage: AC-1, AC-2, AC-3, AC-14, AC-E1, AC-E6, AC-E9, AC-E10, AC-NF1.

### EngineGroup

- Responsibility: generar configuración, administrar los procesos HFS, health
  checks, puerto común, lease, parada y reconciliación de red.
- Location: `src/OpenFolder.Core/Engine/`
- Inputs: raíz, interfaces, manifest y puerto preferido.
- Outputs: estado y conjunto de direcciones verificadas.
- AC coverage: AC-1, AC-9, AC-10, AC-11, AC-12, AC-E1, AC-E2, AC-E6,
  AC-E10, AC-NF3.

### NetworkAddressService

- Responsibility: seleccionar interfaces locales `Private` o `Public`, publicar
  mDNS con el nombre real del equipo (no con un alias personalizado), obtener
  el nombre estándar del equipo y producir direcciones principal/alternativas
  y la URI mDNS-routed.
- Location: `src/OpenFolder.App/Windows/Networking/`
- Inputs: snapshot de red, nombre del equipo, puerto y `MdnsAddress` derivado.
- Outputs: `AddressSet` (sin alias) y eventos de cambio.
- AC coverage: AC-7, AC-9, AC-13, AC-E3, AC-E6, AC-E11.

### SettingsStore

- Responsibility: carga, validación, recuperación y guardado atómico.
- Location: `src/OpenFolder.Core/Settings/`
- AC coverage: AC-3, AC-8, AC-E3, AC-E9.

### SharedFolderService

- Responsibility: enumeración confinada, crear, renombrar, copiar, cancelar y
  preparar operaciones de Papelera.
- Location: `src/OpenFolder.Core/Files/`
- AC coverage: AC-3 a AC-6, AC-15, AC-16, AC-E4, AC-E5, AC-E7, AC-E8,
  AC-NF2.

### WindowsRecycleBin

- Responsibility: enviar un elemento validado a la Papelera sin fallback
  permanente.
- Location: `src/OpenFolder.App/Windows/Files/`
- AC coverage: AC-6, AC-E4.

### MainWindow y MainViewModel

- Responsibility: experiencia tipo carpeta, barra de dirección, estados,
  navegación, drag-and-drop, progreso y diálogos.
- Location: `src/OpenFolder.App/Presentation/`
- AC coverage: AC-4 a AC-8, AC-10, AC-13 a AC-16, AC-E2 a AC-E9, AC-NF2, AC-17.

### QrPresentation

- Responsibility: generar y mantener localmente un código QR de la dirección IP
  principal mientras el servicio está compartiendo. Expone en el ViewModel
  `QrCodeAddress`, `QrCodeImage`, `IsQrCodeVisible` e `IsQrCodeUnavailable`,
  derivados en memoria del `RuntimeSnapshot`. Si la URI no es codificable o el
  generador falla, devuelve `null` y activa el marcador "QR no disponible". La
  representación es local: no envía la URL ni realiza llamadas de red.
- Location: `src/OpenFolder.Core/Networking/QrModuleMatrix.cs`,
  `src/OpenFolder.App/Presentation/QrCodeImageFactory.cs`, renderizado por
  `MainViewModel` y `MainWindow.xaml`.
- AC coverage: AC-17.

## Technology choices

| Decision | Choice | Rationale | New dependency |
|---|---|---|---|
| Escritorio | WPF, C# 14, .NET 10 LTS | Decisión constitucional; integración Windows | No |
| Persistencia | `System.Text.Json` | Incluido, versionable y suficiente | No |
| mDNS/DNS-SD | `dnsapi.dll` vía P/Invoke | API nativa Windows 10; vida ligada al proceso | No |
| Nombre del equipo | `Environment.MachineName` | Valor local automático, no editable ni persistido | No |
| Procesos | `System.Diagnostics.Process` | Identidad, salida y terminación controladas | No |
| Papelera | API shell de Windows vía P/Invoke | No permite fallback silencioso | No |
| Código QR | `QRCoder` 1.8.0 (MIT) | MIT, sin dependencias nativas ni de red, único mantenido activo en .NET, suficiente para ECC nivel M y módulo visual mínimo | Sí (QRCoder 1.8.0, MIT) |
| mDNS host | nombre real del equipo | El responder nativo (Dnscache) solo contesta `A` para nombres reales; publicarlo evita el falso positivo de `DnsServiceRegister` con un host inventado | No |
| Pruebas | MSTest incluido en plantilla .NET | Reduce dependencias y funciona con `dotnet test` | Solo SDK de pruebas |
| Motor | HFS 3.2.2 fijado | Release estable verificada al planear | Binario GPL separado |

No se añade framework MVVM, contenedor DI, ORM, logger ni cliente mDNS. La
composición explícita es suficiente para este alcance. Se introduce una sola
dependencia nueva, `QRCoder` 1.8.0, únicamente para generación local del código
QR; queda registrada en `engines/` notes y revisada por la Enmienda 3.

## Integration points

- HFS: archivo de configuración contractual, proceso hijo y GET de salud.
- Windows DNS-SD: registro/desregistro por interfaz.
- Windows Network List Manager: perfiles `Private`/`Public` y eventos de
  conectividad.
- Windows Shell: Papelera.
- Explorer/WPF: drag-and-drop de rutas locales.
- Sistema de archivos: settings, lease, temporales y raíz compartida.

## Secuencia de arranque

```text
Instancia única
  -> cargar/recuperar settings
  -> validar binario y carpeta
  -> recuperar huérfanos verificables
  -> detectar interfaces locales compatibles
  -> elegir puerto común
  -> iniciar y comprobar grupo HFS
     -> fallo: detener grupo, diálogo fatal, salir
     -> sin red: comprobar HFS loopback, abrir "Sin red local compatible"
     -> perfil Public: mostrar advertencia local antes de abrir la ventana
     -> listo: publicar mDNS, abrir "Compartiendo"
```

## AC coverage map

| AC | Component | Contract/Test target |
|---|---|---|
| AC-1 | BootstrapCoordinator, EngineGroup | `engine-lifecycle.md`; bootstrap integration |
| AC-2 | BootstrapCoordinator | single-instance integration |
| AC-3 | SettingsStore, SharedFolderService | `settings.md`; first-run test |
| AC-4 | SharedFolderService, UI | `file-operations.md`; drag/drop integration |
| AC-5 | SharedFolderService, UI | copy progress/cancel tests |
| AC-6 | SharedFolderService, WindowsRecycleBin | file operation tests |
| AC-7 | NetworkAddressService, UI | `network-addressing.md`; modelo y UI |
| AC-8 | SettingsStore, NetworkAddressService | validation/persistence tests |
| AC-9 | EngineGroup | common-port collision integration |
| AC-10 | EngineGroup, UI | lifecycle state test |
| AC-11 | EngineGroup | owned shutdown integration |
| AC-12 | EngineGroup | `hfs-config.md`; remote permissions E2E |
| AC-13 | NetworkAddressService, UI | private-profile diagnostic test |
| AC-14 | BootstrapCoordinator, UI | first-run notice test |
| AC-15 | SharedFolderService, UI | conflict matrix tests |
| AC-16 | SharedFolderService, BootstrapCoordinator | close/cancel integration |
| AC-17 | QrPresentation, MainViewModel, UI | QR generation + fallback test |
| AC-E1 | BootstrapCoordinator, EngineGroup | startup failure matrix |
| AC-E2 | EngineGroup, UI | unexpected-exit test |
| AC-E3 | SettingsStore, UI | alias boundary tests |
| AC-E4 | WindowsRecycleBin | recycle failure test |
| AC-E5 | SharedFolderService | junction/symlink escape tests |
| AC-E6 | NetworkAddressService, EngineGroup | no-network/recovery integration |
| AC-E7 | SharedFolderService | recursive-copy tests |
| AC-E8 | SharedFolderService | disk/permission fault injection |
| AC-E9 | SettingsStore | corrupt-settings recovery |
| AC-E10 | EngineGroup | lease identity matrix |
| AC-E11 | NetworkAddressService, UI | validación de hostname y degradación |
| AC-X4 | UI, NetworkAddressService | retirada del editor de alias y de la dirección basada en alias |
| AC-NF1 | BootstrapCoordinator | 100-run startup benchmark |
| AC-NF2 | UI, SharedFolderService | 1,000-item interaction benchmark |
| AC-NF3 | EngineGroup | 30-client download test |
| AC-X1 | — | Excluido |
| AC-X2 | — | Excluido |
| AC-X3 | — | Excluido |

## Test strategy

- Unitarias: validación, selección de red/puerto, estados, confinamiento, nombres,
  settings y lease.
- Integración Windows: proceso HFS real, múltiples IP locales cuando el entorno
  lo permita, mDNS, caída, huérfanos y Papelera.
- E2E navegador: lista/descarga y denegación de mutaciones/API.
- Rendimiento: artefactos repetibles para AC-NF1/2/3; AC-NF3 se ejecuta en
  hardware y LAN de referencia, no como prueba unitaria.
- Matriz mínima manual antes de release: Windows 10 y 11; Chrome/Edge en Android,
  Safari en iPadOS; alias e IP.

## Risks

| Risk | Likelihood | Impact | Mitigation | Verification |
|---|---|---|---|---|
| Config HFS cambia o no deniega una capacidad | Medium | High | fijar 3.2.2, checksum y fixture contractual | E2E de permisos y API |
| Alias `.local` varía entre tablets/redes | High | Medium | API nativa, estado explícito e IP siempre visible | matriz física mDNS/IP |
| Nombre del equipo no resuelve en una tablet | Medium | Medium | presentarlo como alternativa no garantizada y conservar IP | matriz física hostname/IP |
| Varias instancias leen la misma raíz | Low | High | remoto solo lectura; grupo transaccional | 30 descargas y cambios locales |
| Escape por junction/symlink o carrera | Medium | High | rechazar reparse points, canonicalizar y revalidar | pruebas adversariales |
| Matar un proceso ajeno por PID reutilizado | Low | High | PID + hora + ruta + hash + token; fail closed | matriz de lease huérfano |
| Colisión del puerto entre reserva y HFS | Medium | Medium | arranque de grupo transaccional y un fallback | prueba con ocupación concurrente |
| Arranque excede 5 s con varias redes | Medium | High | procesos paralelos, health checks concurrentes, límite de interfaces | benchmark de 100 inicios |
| Perfil `Public` contiene dispositivos no confiables | Medium | High | advertencia antes de mostrar la ventana, contenido no sensible y acceso remoto estrictamente de solo lectura | prueba de bootstrap y E2E de permisos |
| GPL-3.0 mal cumplida al distribuir | Low | High | avisos, licencia, procedencia y oferta/código fuente aplicable | checklist de release |

## Technical out of scope

- Frontend web definitivo, HTTPS, autenticación, subidas y administración remota.
- Instalador, firma, actualización automática y pipeline de release final.
- Soporte fuera de Windows 10/11 x64.
- Modificar o compilar un fork de HFS.
- Telemetría y analítica.

## Gate 2

- [x] Cada MUST está mapeado.
- [x] El plan cumple la constitución.
- [x] Los contratos incluyen entradas, salidas y errores.
- [x] El modelo cubre las entidades persistentes y efímeras relevantes.
- [x] Todo riesgo de impacto High tiene mitigación.
- [x] No hay abstracciones o dependencias innecesarias.
- [x] Contratos marcados `LOCKED`.
- [x] Aprobado por el responsable del proyecto el 2026-08-03.

## Change history

### 1.5.0 — 2026-08-05

- Enmienda 5 aprobada: nuevo componente `MdnsResponder` en
  `OpenFolder.Core/Networking/`, que atiende consultas mDNS `A` para
  `<alias>.local` y `<computername>.local` sobre las interfaces aprobadas.
- Se ubica en `Core` y no en `App/Windows` porque usa exclusivamente
  `System.Net.Sockets` de la BCL, sin P/Invoke: queda comprobable en
  pruebas unitarias sin Windows. La lógica de protocolo se separa en
  `MdnsMessage` (parseo y construcción puros, sin E/S) para poder probar el
  formato de respuesta sin abrir sockets.
- Motivo técnico: Windows responde las *legacy unicast queries* solo por
  multicast; en redes con aislamiento de clientes la respuesta se pierde. El
  responder propio contesta por unicast al puerto de origen, que es el camino
  que sí atraviesa esas redes (el mismo por el que la IP siempre funcionó).
- Coexiste con la publicación DNS-SD nativa de la Enmienda 4: `EngineGroup`
  y `NetworkReconciler` arrancan y detienen ambos; un cambio de alias, de red
  o del conjunto aprobado los reinicia juntos.
- Riesgo `Medium`: otro proceso (navegador Chromium) puede acaparar el socket
  5353. Mitigación: `SO_REUSEADDR` más degradación explícita a IP con
  `aliasStatus = Unavailable` (AC-19); nunca se muestra la dirección como
  disponible si el responder no está activo.
- Sin dependencias nuevas. AC-18 y AC-19 se añaden al mapa de cobertura;
  AC-7, AC-8 y AC-X4 se reformulan por el regreso del alias.

### 1.4.0 — 2026-08-05

- Enmienda 4 aprobada: `NetworkAddressService` publica DNS-SD con
  `hostName = <computername>.local` e instancia `Open Folder-<computername>`.
  Se elimina la publicación basada en alias; el componente ya no recibe ese
  parámetro. La fila AC-7 del mapa de cobertura pasa a depender del
  `MdnsAddress` derivado.
- Sin nuevas dependencias: la decisión aprovecha que el responder nativo
  contesta `A` solo para el nombre real del equipo.
- AC-X4 añadido al mapa.

### 1.3.0 — 2026-08-05

- Enmienda 3 aprobada: nuevo componente `QrPresentation` para generar y
  presentar localmente el código QR de la dirección IP principal mientras el
  servicio está compartiendo.
- Única dependencia añadida: `QRCoder` 1.8.0 (MIT), registrada en la tabla de
  decisiones. Sin red, sin telemetría, sin persistencia adicional.
- AC-17 añadido al mapa de cobertura con pruebas en `OpenFolder.Core.Tests`.

### 1.2.0 — 2026-08-04

- Enmienda 2 aprobada: `NetworkAddressService` obtiene el nombre del equipo y
  añade una URI automática no editable al `AddressSet`.
- No se añade persistencia ni dependencia; la IP continúa siendo el respaldo
  obligatorio y el alias mDNS conserva su comportamiento independiente.

### 1.1.0 — 2026-08-04

- Enmienda 1 aprobada: selección de perfiles Windows `Private` y `Public`.
- Se mantiene el binding por IPv4 exacta, RFC1918, interfaz física y puerta de
  enlace; no se modifican firewall, router ni port forwarding.
- El bootstrap añade una advertencia local cuando la selección activa incluye
  una red con perfil `Public`.

### 1.0.0 — 2026-08-03

- Gate 2 aprobado por el responsable del proyecto.
- Arquitectura, modelo y contratos bloqueados para la implementación.
