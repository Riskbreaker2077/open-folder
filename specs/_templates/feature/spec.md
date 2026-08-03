# <Nombre de la feature>

Status: Draft
Version: 0.1.0
Last updated: <YYYY-MM-DD>

## Overview

<Descripción no técnica del problema y el resultado esperado.>

## Corrected assumptions

- Roles: <confirmed/correction>
- Data ownership: <confirmed/correction>
- Error behavior: <confirmed/correction>
- Integration: <confirmed/correction>
- Scope: <confirmed/correction>
- Performance: <confirmed/correction>

## User stories

As a <role>, I want <goal> so that <benefit>.

## Boundaries

### Always do

- <regla>

### Ask first

- Introducir dependencias, plugins o servicios nuevos.
- Cambiar permisos, exposición de red o clasificación de datos.
- Ampliar el alcance más allá de los criterios aprobados.

### Never do

- Contradecir `constitution.md`.
- Añadir comportamiento no cubierto por un criterio.
- Modificar contratos pertenecientes a otra feature.

## Acceptance criteria

### AC-1: <Título> [MUST]

Given <contexto>
When <acción>
Then <resultado observable>

### AC-E1: <Caso de error> [MUST]

Given <condición inválida o límite>
When <acción>
Then <error o comportamiento observable>

### AC-NF1: <Requisito no funcional> [MUST]

Given <entorno y carga medibles>
When <operación>
Then <umbral verificable>

### AC-X1: <Exclusión deliberada> [WONT]

Esta iteración no incluye <capacidad>. Razón: <motivo>.

## Out of scope

- <elemento>

## Open questions

- [NEEDS CLARIFICATION] <pregunta>

## Gate 1

- [ ] Todos los MUST son verificables independientemente.
- [ ] No contiene decisiones de tecnología o implementación.
- [ ] No quedan `[NEEDS CLARIFICATION]`.
- [ ] Incluye errores y casos límite.
- [ ] El alcance excluido es explícito.
- [ ] Todo AC tiene prioridad MoSCoW.
- [ ] Los NFR tienen umbrales medibles.
- [ ] Aprobado por: <persona y fecha>
