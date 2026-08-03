# Instrucciones para agentes

## Fuente de verdad

Lee `constitution.md` completo antes de cualquier tarea. Para una funcionalidad,
lee también su `spec.md`, `plan.md`, `data-model.md`, los contratos aplicables y
`tasks.md`.

Si un documento de menor nivel contradice uno de mayor nivel, detén el trabajo:

1. `constitution.md`
2. `spec.md`
3. `plan.md` y `data-model.md`
4. `contracts/`
5. `tasks.md`
6. implementación

No ajustes silenciosamente un documento superior para justificar el código.

## Flujo SDD obligatorio

- No crear una feature mientras el Gate 0 de la constitución esté pendiente.
- Antes de redactar `spec.md`, presentar supuestos sobre roles, permisos,
  propiedad de datos, errores, integraciones, alcance y rendimiento.
- No avanzar de fase sin aprobación humana del gate correspondiente.
- Todo criterio `[MUST]` debe ser verificable de forma independiente.
- Resolver todo `[NEEDS CLARIFICATION]` antes de crear `plan.md`.
- Congelar los contratos después del Gate 2.
- Escribir pruebas antes de cada implementación.
- Una tarea debe caber en una sesión y modificar como máximo tres archivos,
  salvo justificación aprobada.
- Validar drift antes de cerrar una feature.

## Límites de seguridad

- Nunca usar, ejecutar, empaquetar ni copiar código de HFS 2.
- No exponer el servicio a Internet, crear reglas de port forwarding ni activar
  UPnP/NAT-PMP.
- No habilitar escritura, subida, renombrado o borrado remoto para estudiantes
  salvo que una especificación futura lo autorice expresamente.
- No servir rutas fuera de la raíz compartida ni seguir enlaces que escapen de
  ella.
- No registrar rutas completas, nombres sensibles, credenciales, tokens ni
  contenido de archivos.
- No añadir plugins de HFS ni dependencias sin justificación en el plan y
  aprobación humana.
- No introducir telemetría ni conexiones salientes requeridas para operar.

## Cambios fundamentales

Usa un proceso de enmienda con evaluación de impacto antes de cambiar:

- la constitución;
- criterios de aceptación aprobados;
- contratos bloqueados;
- el modelo de permisos;
- el límite LAN-only;
- la forma de integrar o distribuir HFS 3.

## Git

- No trabajar directamente sobre una rama protegida si se configura una.
- Mantener documentación y código relacionado en la misma rama.
- Un commit por tarea implementada, incluyendo la actualización de `tasks.md`.
- No hacer push, publicar releases ni desplegar sin solicitud explícita.
