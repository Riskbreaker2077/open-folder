# Tasks: <Nombre de la feature>

Status: Draft
Last updated: <YYYY-MM-DD>

## Plan reference

Implements: `specs/<feature>/plan.md`

## Tasks

- [ ] **TASK-001** [S] Escribir pruebas para <componente>
  - Tests: <AC-1, AC-E1>
  - Files: <máximo tres>
  - Depends on: none

- [ ] **TASK-002** [S] Implementar <componente>
  - Satisfies: <AC-1, AC-E1>
  - Plan: `<sección>`
  - Contract: `specs/<feature>/contracts/<archivo>.md`
  - Files: <máximo tres>
  - Depends on: TASK-001

- [ ] **TASK-003** [M] Prueba de integración de <flujo>
  - Tests: <ACs>
  - Depends on: TASK-002

## Legend

- `[S]`: menos de una hora.
- `[M]`: una a tres horas.
- `[L]`: tres a seis horas; dividir salvo justificación.
- `[P]`: paralelizable sin escrituras compartidas.

## Gate 3

- [ ] Cada implementación tiene una prueba anterior.
- [ ] Ninguna tarea modifica más de tres archivos sin justificación.
- [ ] Las pruebas citan AC concretos.
- [ ] Las implementaciones citan plan y contratos concretos.
- [ ] Las dependencias forman un DAG.
- [ ] Las tareas `[P]` no comparten destinos de escritura.
- [ ] Aprobado por: <persona y fecha>
