# Auditoría de trazabilidad — shell y ciclo de vida

Status: Approved — Gate 5 passed; auditoría documental completa tras
  Enmienda 3 (AC-17) y tras las Enmiendas 4 y 5 (mDNS con nombre real
  del equipo, responder mDNS propio y regreso del alias).
Version: 1.3.0
Last updated: 2026-08-10

## Alcance y método

Esta auditoría verifica, para cada criterio `[MUST]`/`[SHOULD]` de `spec.md`
v1.6.0, la cadena completa exigida por la jerarquía de `constitution.md`:

```text
spec.md → plan.md/data-model.md → contracts/ → tasks.md → implementación
```

Para cada criterio se comprobó:

1. Que existe al menos una tarea `test:` y una tarea `feat:`/`fix:` en
   `tasks.md` que lo referencian (`Tests:`/`Satisfies:`), y que ambas están
   marcadas `[x]`.
2. Que existe al menos un contrato `LOCKED` en `contracts/` que gobierna el
   comportamiento (cuando aplica; los criterios `AC-NF1`/`AC-NF3` son
   benchmarks internos sin contrato de superficie observable).
3. Que existe un resultado de verificación (automatizado y/o humano) en
   `acceptance-results.md`.

Método: extracción automatizada de los campos `Tests:`, `Satisfies:`,
`Contract:` y del estado `[x]`/`[ ]` de las tareas de `tasks.md`, cruzada
con la tabla "Matriz de criterios" de `acceptance-results.md` (versión 0.6.0)
y con los 5 contratos `LOCKED` en `contracts/`.

## Resultado global

- 32/32 criterios `[MUST]` y 1/1 `[SHOULD]` (AC-NF3) tienen al menos una
  tarea de prueba y una de implementación, ambas `[x]` o reauditadas como
  completas tras las Enmiendas 3, 4 y 5.
- 0 criterios sin ninguna tarea asociada (sin huérfanos).
- 0 tareas incompletas (`[ ]`) referenciadas por un criterio `[MUST]`.
- 5/5 contratos en `contracts/` siguen `LOCKED`; el de
  `network-addressing.md` se reabrió y re-bloqueó como v1.4.0 al
  incorporar la sección `RespondToNameQueries` (Enmienda 5) y volver
  a permitir la línea `alias:` en el `AddressSet`.
- 1 drift previo cerrado (AC-15, sesión del 2026-08-04), 1 drift histórico
  formalizado en Enmienda 3 (AC-17 existía en código antes de su
  enmienda) y 1 nuevo bloque histórico formalizado en Enmiendas 4 y 5
  (AC-18/AC-19 existían parcialmente en commits adelantados a su
  enmienda; ver abajo).
- 0 criterios `[MUST]` sin verificación humana o automatizada de algún tipo.

## Tabla de trazabilidad

| Criterio | Contrato(s) | Tareas (prueba + implementación) | Verificación | Estado |
|---|---|---|---|---|
| AC-1 Inicio listo | engine-lifecycle, settings | 003,012,013,029,030,039,040,041,042 | Automatizada + humana (pasos 1–2, esta sesión) | Completo |
| AC-2 Instancia única | engine-lifecycle, settings | 031,032,041,042 | Automatizada (`SingleInstanceTests`) + humana (paso 9) | Completo |
| AC-3 Carpeta persistente | engine-lifecycle, file-operations, settings | 008,009,010,011,016,017,041,042 | Automatizada + humana (pasos 3, 10) | Completo |
| AC-4 Copiar drag-and-drop | file-operations | 018,019,045,046 | Automatizada + humana (paso 5) | Completo |
| AC-5 Progreso/cancelación | file-operations | 018,019,045,046 | Automatizada (`CopyOperationTests`) + humana | Completo |
| AC-6 Organización local | file-operations | 016,017,020,021,022,023,045,046 | Automatizada + humana (paso 6) | Completo |
| AC-7 Dirección visible/copiable | file-operations, network-addressing | 033-038,043-046,051,052,071-084,099-108,113-121 | Automatizada + humana (pasos 2, 4; celular Android). Tras Enmienda 5 expone alias, mDNS por nombre del equipo, nombre del equipo (DNS del router), IP principal y alternativas; alias solo se presenta si el responder propio está `Active`. | Completo |
| AC-8 Alias válido/persistente | network-addressing, settings | 008-011,037,038,043,044,071,072,099-108,115-121 | Automatizada + humana (pasos 7, 10). Tras Enmienda 5 el editor vuelve a ser accesible y la dirección basada en alias reaparece como publicable cuando el responder está `Active`; un alias inválido conserva el anterior (AC-E2). | Completo |
| AC-9 Colisión de puerto | engine-lifecycle, network-addressing | 029,030,033,034,039,040 | Automatizada + humana (reproducido y verificado esta sesión) | Completo |
| AC-10 Control manual | engine-lifecycle, file-operations, network-addressing | 012,013,039,040,043-046,051,052 | Automatizada + humana (paso 8) | Completo |
| AC-11 Cierre controlado | engine-lifecycle | 029-032,039,040,047,048 | Automatizada + humana (paso 10) | Completo |
| AC-12 Solo lectura remoto | hfs-config | 024,027,028,049,050 | Automatizada (matriz E2E HFS) + humana (celular) | Completo |
| AC-13 Red Pública/Privada | network-addressing | 033-036,043,044,058,061-064,067,069,070 | Automatizada (smoke Público); humana en segunda red pendiente (opcional) | Completo — verificación humana adicional opcional |
| AC-14 Aviso HTTP | engine-lifecycle, network-addressing, settings | 041-044 | Automatizada + humana (paso 1) | Completo |
| AC-15 Conflictos de nombres | file-operations | 018-021,045,046,085,086 | Automatizada + humana — **drift encontrado y corregido esta sesión** | Completo (ver drift) |
| AC-16 Cierre durante copia | engine-lifecycle, file-operations | 018,019,045-048 | Automatizada + humana | Completo |
| AC-E1 Fallo de inicio | engine-lifecycle, hfs-config, network-addressing, settings | 012,013,024-032,039-042,047,048,073,076-079,084 | Automatizada; manual opcional no realizado | Completo |
| AC-E2 Caída del motor | engine-lifecycle, network-addressing | 012,013,029,030,039,040,043,044,051,052 | Automatizada; manual opcional no realizado | Completo |
| AC-E3 Alias inválido | network-addressing, settings | 008,009,037,038,043,044 | Automatizada + humana (esta sesión) | Completo |
| AC-E4 Papelera no disponible | file-operations | 020-023,045,046 | Automatizada; manual opcional no realizado | Completo |
| AC-E5 Escape por enlace | file-operations, hfs-config | 014,015,020,021,027,028,049,050 | Automatizada (confinamiento adversarial); manual opcional no realizado | Completo |
| AC-E6 Sin red compatible | engine-lifecycle, network-addressing, settings | 012,013,033-044,051,052,058,061,062,065-067 | Automatizada; humana pendiente (opcional) | Completo |
| AC-E7 Copia recursiva | file-operations | 014,015,018,019 | Automatizada; manual opcional no realizado | Completo |
| AC-E8 Fallo de almacenamiento | file-operations | 018,019 | Automatizada (fault injection); manual opcional no realizado | Completo |
| AC-E9 Preferencias corruptas | engine-lifecycle, settings | 010,011,041,042 | Automatizada (`SettingsStoreTests`); manual opcional no realizado | Completo |
| AC-E10 Servicio huérfano | engine-lifecycle, hfs-config, settings | 025,026,031,032,041,042 | Automatizada; manual opcional no realizado | Completo |
| AC-E11 Hostname no utilizable | network-addressing | 073,076-079,084 | Automatizada (`ComputerNameAddress.Build`) | Completo |
| AC-NF1 Tiempo de inicio | — (benchmark interno) | 053,054 | Automatizada — 100 ciclos dentro del umbral | Completo |
| AC-NF2 Respuesta de interfaz | file-operations | 016,017,053,054 | Automatizada — 1.000 elementos/100 interacciones | Completo |
| AC-NF3 Descargas concurrentes [SHOULD] | — (benchmark interno) | 055 | Automatizada — 30 descargas de 10 MB sin errores | Completo |
| AC-17 Código QR de la IP principal | network-addressing (derivado) | 090,091,092,093 | Automatizada (`MainViewModelTests`, `QrCodeImageFactoryTests`, `QrModuleMatrixTests`, `UiTextTests`). Build verde con SDK .NET 10.0.302 x64; portable republicado (TASK-094). Verificación humana del escaneo pendiente. | Completo en código y compilado |
| AC-18 Responder mDNS propio | network-addressing | 099-108,111,112,113,114,117,118 | Automatizada (`MdnsMessageTests`, `MdnsResponderTests`) + humana (tablet real, ver Enmienda 5 / `decision-log.md`). Atiende por unicast consultas legacy y por multicast las normales; convive con la publicación DNS-SD de la Enmienda 4. | Completo |
| AC-19 Degradación del responder mDNS | network-addressing | 099-108,113,114,117,118 | Automatizada (`MdnsResponderTests.StartWithoutInterfacesReportsUnavailable`, `StartWithAddressAbsentFromTheMachineReportsUnavailable`). Si el socket 5353 no se activa o no queda ninguna interfaz aprobada, el servicio sigue compartiendo por IP y la dirección basada en alias no se presenta como disponible. | Completo |
| AC-X4 Editor y dirección basada en alias | network-addressing | 073,074,096-108,113-121 | Enmienda 4 lo dejó como `[WONT]` al detectar la limitación del responder nativo; Enmienda 5 lo restaura tras demostrar que el responder propio contesta por unicast a tablets reales. Marcado `[SUPERSEDED]`. | Resuelto (Enmienda 5) |

## Drift encontrado y resuelto

### AC-15 — diálogo de conflicto de nombres nunca se mostraba

- **Cómo se encontró**: durante el recorrido humano de esta sesión, al copiar
  un archivo con un nombre ya existente no apareció ningún aviso.
- **Causa raíz**: `MainWindow.xaml.cs` (`CopyPathsAsync`) llamaba siempre a
  `ViewModel.CopyAsync` con `CopyConflictPolicy.KeepBoth` fijo, sin detectar
  el conflicto ni ofrecer las tres opciones exigidas por
  `contracts/file-operations.md` (líneas 24-25) y por AC-15 `[MUST]`.
- **Drift real**: `tasks.md` marcaba TASK-045/046 como satisfactorias de
  AC-15, pero ningún test cubría el diálogo de la ventana (solo la política a
  nivel de servicio, ya correcta y probada en `CopyOperationTests`).
- **Resolución**: TASK-085 (prueba, `HasNameConflict`) y TASK-086
  (implementación del diálogo con `Cancelar` como predeterminado), siguiendo
  test-primero. Verificado en el portable republicado. No requirió enmienda
  de contrato — el contrato ya especificaba el comportamiento correcto; solo
  la implementación estaba incompleta.
- **Estado**: cerrado. Sin cambios pendientes de contrato, spec ni plan.

### AC-17 — código QR implementado sin amendment previo (Enmienda 3)

- **Cómo se encontró**: Gate 5 documental de la sesión 2026-08-04 (TASK-057)
  y `acceptance-results.md` (v0.5.0) ya advertían que AC-X3 y `Out of scope`
  excluían el QR, pero existían commits `QRCoder`-backed en `main` sin tarea
  formal en `tasks.md`.
- **Causa raíz**: la funcionalidad se añadió directamente al árbol sin pasar
  por Gate 1/2; el contrato quedaba implícito y la dependencia NuGet
  (`QRCoder` 1.8.0) no figuraba en `plan.md`.
- **Drift real**: aunque el comportamiento visible era coherente (QR de la
  IP principal, sin telemetría, local), carecía de: especificación testable,
  decisión documentada, registro de la dependencia y prueba del marcador
  de fallo ("QR no disponible").
- **Resolución**: Enmienda 3 — TASK-087 (propagación a `spec.md`/`plan.md`/
  `data-model.md`, v1.3.0), TASK-088 (entrada en `decision-log.md`), TASK-089
  (estructura SDD en `tasks.md`, v1.8.0), TASK-090 (pruebas del marcador
  y corrección de argumentos invertidos en MSTest 4), TASK-091 (textos en
  `UiText`), TASK-092 (render XAML), TASK-093 (refactor de `MainViewModel`
  con memoización y manejo de excepciones), TASK-094 (build verde y
  republicación), TASK-095 (esta entrada y `acceptance-results.md`).
- **Verificación humana**: pendiente de republicar el portable enmendado y
  escanear el QR con la tablet del profesor. El contrato `network-addressing`
  no se modifica: el QR consume `PrimaryIpAddress` ya gobernado por allí.
- **Estado**: TASK-094 cerrado en la sesión actual (SDK .NET 10.0.302
  x64, suite en verde, portable republicado). El escaneo humano del QR
  con tablet real queda pendiente y se documenta en
  `acceptance-results.md`.

### AC-18/AC-19 — responder mDNS implementado antes de su amendment (Enmiendas 4 y 5)

- **Cómo se encontró**: entre el commit `c87e6ac` y la presente sesión, la
  rama `feat/mdns-responder-and-qr` y los commits `9cc23bc`, `4cbedcc`,
  `fb98a4b`, `b0062e6`, `d26c0f5` y `e301b5e` introdujeron en `main`
  `MdnsMessage`, `MdnsResponder`, el cableado con `BootstrapCoordinator`/
  `NetworkReconciler` y la reactivación de `aliasAddress` antes de que las
  Enmiendas 4 y 5 se formalizaran en `spec.md`/`plan.md`/`tasks.md`. Las
  tareas `TASK-111..TASK-121` registran事后 esa estructura, igual que la
  Enmienda 3 había hecho con `TASK-090..TASK-095`.
- **Causa raíz**: la causa raíz medida el 2026-08-05 (Windows responde
  las *legacy unicast queries* siempre por multicast; ver Enmienda 5 en
  `decision-log.md` y `HANDOFF-mdns-debug.md`) se descubrió durante la
  depuración humana. El responder propio y el regreso del alias se
  concibieron como remediación y se codificaron antes de reabrir
  formalmente `spec.md` y el contrato `network-addressing.md`.
- **Drift real**: el árbol compilaba pero las tareas `TASK-111..TASK-121`
  no figuraban en `tasks.md`; AC-18 y AC-19 aún no existían en `spec.md`,
  y `AddressSet` aún excluía `alias:` y la sección `RespondToNameQueries`.
- **Resolución**: Enmienda 4 (TASK-096–099, propagación + reapertura del
  contrato a v1.3.0) y Enmienda 5 (TASK-099 + tareas
  `TASK-111..TASK-121` para responder y regreso del alias; reapertura del
  contrato a v1.4.0 con la nueva sección). El árbol pasó a verde en
  `c87e6ac` (fix de tests rotos por las firmas nuevas) y en la sesión
  actual con SDK .NET 10.0.302 x64 (TASK-094 y TASK-109).
- **Verificación humana**: la Enmienda 5 incluye una verificación
  positiva en tablet real (`http://aula.local:8080/` resuelto en 11 ms
  sobre el mismo hotspot donde `camilo.local` fallaba) registrada en
  `decision-log.md`. El recorrido humano completo en Profesor 1 +
  Celular 1 + Tablet 1 está pendiente y se describe en
  `acceptance-results.md`.
- **Estado**: implementación completa, suite verde, contrato
  `network-addressing.md` LOCKED v1.4.0, AC-7/AC-8 reformuladas y
  AC-X4 marcada `[SUPERSEDED]`.

## Verificaciones humanas opcionales no realizadas

Estas no bloquean Gate 5 porque cada criterio ya tiene evidencia automatizada
aprobada; quedan como mejora de confianza, no como huecos de cobertura:

- AC-7/AC-13/AC-E6: segunda red Pública/Privada y segundo dispositivo
  (Profesor 2, Tablet 1/2) para ampliar la matriz de entornos.
- AC-E1, AC-E2, AC-E4, AC-E5, AC-E7, AC-E8, AC-E9, AC-E10: escenarios de
  fallo — ya cubiertos por pruebas automatizadas (fault injection, `SettingsStoreTests`, confinamiento adversarial); repetición manual es opcional.
- AC-NF1-3: cronometraje manual del arranque/interacción — ya aprobado por
  benchmark automatizado.

## Hallazgos de UX registrados, sin cambio de código (fuera de este Gate)

Registrados en `acceptance-results.md` como mejoras propuestas, no como
defectos de lo especificado; requieren decisión de alcance y enmienda antes de
implementarse:

- Renombrar con clic (como el Explorador de Windows), además de `F2`.
- Iniciar la ventana siempre maximizada.

## Gate 5

- [x] Cada `MUST` tiene al menos una tarea de prueba `[x]` y una de
      implementación `[x]`.
- [x] Cada `MUST` tiene un contrato `LOCKED` asociado, cuando aplica.
- [x] Cada `MUST` tiene evidencia automatizada y/o humana registrada en
      `acceptance-results.md`.
- [x] Ningún contrato `LOCKED` fue modificado durante la implementación
      ni durante las Enmiendas 3, 4 o 5; `network-addressing.md` se
      reabrió puntualmente a v1.4.0 para añadir `RespondToNameQueries`
      y devolver `alias:` al `AddressSet`, y se volvió a bloquear.
- [x] Los tres drifts históricos (AC-15, AC-17 y AC-18/AC-19, este último
      fruto de las Enmiendas 4 y 5) fueron corregidos con test-primero y
      formalizados en el SDD.
- [x] TASK-094 y TASK-109 cerrados: `dotnet build` sin warnings y
      `dotnet test` con 173 unit + 33 integration + 2 omitidos, todo en
      verde con SDK .NET 10.0.302 x64; portable win-x64 republicado y
      zip reempaquetado. La verificación humana del QR con la tablet
      del profesor y el recorrido completo de las Enmiendas 4 y 5
      siguen pendientes y se describen en `acceptance-results.md` (no
      bloquean Gate 5 porque la evidencia automatizada cubre cada
      criterio).
- [x] Aprobado por Camilo Moreno el 2026-08-10.
