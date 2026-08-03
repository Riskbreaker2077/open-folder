# Flujo Spec-Driven Development

Este directorio contiene las especificaciones que gobiernan la implementación
de `open-folder`.

## Estructura por feature

```text
specs/
├── _templates/
│   └── feature/
├── decisions/
│   └── adr-NNNN-titulo.md
├── NNN-nombre-feature/
│   ├── spec.md
│   ├── research.md          # opcional, antes del plan
│   ├── plan.md
│   ├── data-model.md        # usar “No aplica” cuando corresponda
│   ├── contracts/
│   ├── tasks.md
│   └── decision-log.md
└── archive/
```

Para iniciar una feature, se copia `_templates/feature/` con el siguiente número
disponible. No se copian plantillas mientras el Gate 0 esté pendiente.

## Fases y gates

### Fase 0 — Constitución

Revisar `constitution.md`, resolver `[PENDING]` y aprobar el Gate 0. La
constitución aplica completa a todas las features.

### Fase 1 — Especificar

1. Presentar supuestos sobre roles, propiedad, errores, integraciones, alcance y
   rendimiento.
2. Corregir los supuestos con el responsable humano.
3. Escribir `spec.md` sin decisiones de implementación.
4. Resolver todos los `[NEEDS CLARIFICATION]`.
5. Aprobar Gate 1.

### Fase 2 — Planear

Crear `plan.md`, `data-model.md` y contratos. Cada `[MUST]` debe mapearse a un
componente y, cuando aplique, a un contrato. Aprobar Gate 2 y marcar los
contratos `LOCKED`.

### Fase 3 — Dividir en tareas

Crear `tasks.md`: tareas atómicas, dependencias explícitas y pruebas antes de
implementación. Aprobar Gate 3.

### Fase 4 — Implementar

Ejecutar una tarea por contexto y commit. Verificar pruebas, contratos, alcance y
constitución antes de marcarla completa.

### Fase 5 — Validar

Construir una matriz `AC → prueba → implementación`, ejecutar la suite completa y
reportar cualquier drift. Una feature solo se archiva con Gate 5 aprobado.

## Reglas de cambios

- Si cambia un requisito, primero se presenta un análisis de impacto.
- Tras aprobación, se actualiza en orden:
  `spec → plan → contracts/data-model → tasks → implementación`.
- Nunca se cambia un contrato bloqueado directamente durante implementación.
- Las especificaciones se versionan y permanecen en el repositorio.
