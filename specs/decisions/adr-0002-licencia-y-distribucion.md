# ADR-0002: Licencia y formatos de distribución

Status: Accepted
Date: 2026-08-10
Decision maker: Camilo Moreno
Supersedes: sección “Distribución” de `adr-0001-foundation-architecture.md`

## Context

La constitución 1.0.0 exigía una aplicación portable y un instalador, pero el
entregable construido y documentado como `OpenFolder-Setup.exe` era en realidad
una publicación autocontenida de archivo único. No instalaba componentes, no
creaba accesos directos ni modificaba el sistema. El repositorio tampoco tenía
una licencia raíz definida, aunque HFS 3 ya se distribuía bajo GPL-3.0.

## Decisión

1. Open Folder se licencia bajo GNU GPL-3.0-only.
2. Cada release publica dos formatos producidos desde el mismo commit:
   - `OpenFolder-win-x64.zip`, paquete portable autocontenido;
   - `OpenFolder-win-x64.exe`, ejecutable único autocontenido.
3. Ninguno de los dos formatos se presenta como instalador.
4. Ambos conservan HFS 3, sus avisos y su licencia. La release enlaza el código
   fuente correspondiente mediante los archivos fuente generados por GitHub.

## Evaluación de impacto

- **Roles y permisos:** sin cambios.
- **Propiedad o persistencia de datos:** sin cambios.
- **Errores y ciclo de vida:** sin cambios.
- **Integraciones y contratos LOCKED:** sin cambios.
- **LAN-only y seguridad:** sin cambios; no se añaden procesos privilegiados.
- **Dependencias:** sin dependencias nuevas.
- **Código funcional:** sin cambios; solo se incluye la licencia raíz en la
  salida publicada.
- **Documentación y release:** se corrigen nombres, instrucciones y artefactos.

## Alternativas descartadas

- Crear un instalador WiX, Inno Setup o MSIX: añade una nueva herramienta,
  comportamiento de instalación y superficie de mantenimiento sin necesidad
  demostrada para el MVP.
- Mantener el nombre `Setup`: induce a esperar una instalación que no ocurre.

## Aprobación

Aprobado por Camilo Moreno el 2026-08-10.
