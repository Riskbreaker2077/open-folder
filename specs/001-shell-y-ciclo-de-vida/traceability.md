# Auditoría de trazabilidad — shell y ciclo de vida

Status: Gate 5 — auditoría documental completa
Version: 1.0.0
Last updated: 2026-08-04

## Alcance y método

Esta auditoría verifica, para cada criterio `[MUST]`/`[SHOULD]` de `spec.md`
v1.2.0, la cadena completa exigida por la jerarquía de `constitution.md`:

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
`Contract:` y del estado `[x]`/`[ ]` de las 86 tareas de `tasks.md`, cruzada
con la tabla "Matriz de criterios" de `acceptance-results.md` (versión 0.5.0)
y con los 5 contratos `LOCKED` en `contracts/`.

## Resultado global

- 30/30 criterios `[MUST]` y 1/1 `[SHOULD]` (AC-NF3) tienen al menos una
  tarea de prueba y una de implementación, ambas `[x]` completas.
- 0 criterios sin ninguna tarea asociada (sin huérfanos).
- 0 tareas incompletas (`[ ]`) referenciadas por un criterio `[MUST]`.
- 5/5 contratos en `contracts/` están `LOCKED` y ninguno fue modificado
  durante la implementación (verificado contra el histórico de cambios de
  cada contrato).
- 1 drift encontrado y **resuelto** durante esta sesión: AC-15 (ver abajo).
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
| AC-7 Dirección visible/copiable | file-operations, network-addressing | 033-038,043-046,051,052,071-084 | Automatizada + humana (pasos 2, 4; celular Android) | Completo — ver nota de resolución de nombres |
| AC-8 Alias válido/persistente | network-addressing, settings | 008-011,037,038,043,044,071,072 | Automatizada + humana (pasos 7, 10) | Completo |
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
- [x] Ningún contrato `LOCKED` fue modificado durante la implementación.
- [x] El único drift encontrado (AC-15) fue corregido con test-primero y
      verificado en el portable republicado.
- [ ] Aprobado por el responsable del proyecto.
