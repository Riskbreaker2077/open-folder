# open-folder

Aplicación de escritorio para compartir archivos desde un computador hacia
tablets conectadas a la misma red local. El profesor administra una carpeta
visual y los estudiantes acceden a su contenido de solo lectura desde el
navegador, mediante una dirección de intranet fácil de escribir.

## Estado

La constitución 1.0.0 y los Gates 0–3 están aprobados. La primera feature,
**ventana inicial y ciclo de vida del servicio**, está implementada y lista para
aceptación humana en Windows 10/11 x64.

La suite automatizada compila con .NET 10 y valida el shell WPF, operaciones de
archivos, confinamiento de rutas, HFS 3.2.2, red, ciclo de vida y rendimiento.
La interfaz web definitiva, el instalador final y la firma de código siguen
fuera del alcance de esta feature.

## Probar el programa

El paquete local autocontenido se genera en
`artifacts/human-test/open-folder/OpenFolder.exe`. Para reconstruirlo:

```powershell
dotnet publish src/OpenFolder.App/OpenFolder.App.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained true `
  --output artifacts/human-test/open-folder
```

Conecta el computador y las tablets a la misma red, configura el perfil de
Windows como **Privado** y sigue
`specs/001-shell-y-ciclo-de-vida/acceptance-results.md`. No configures
port forwarding ni compartas datos sensibles.

## Principios del producto

- Funciona dentro de la red local; no requiere Internet para compartir.
- El computador del profesor es el servidor y la fuente de los archivos.
- Las tablets no instalan ninguna aplicación: utilizan el navegador.
- Los estudiantes tienen acceso de solo lectura por defecto.
- HFS 3 se reutiliza como motor de transferencia; HFS 2 está prohibido.
- La interfaz del profesor se presenta como una carpeta, no como un panel
  técnico de servidor.

## Stack aprobado

- Windows 10/11 de 64 bits.
- C# 14, .NET 10 LTS y WPF para la aplicación de escritorio.
- HFS 3 empaquetado como proceso interno separado.
- HTTP dentro de la LAN para material educativo no sensible.
- Dirección inicial `http://clase.local:8080`, personalizable, con IP de
  respaldo.
- Distribución portable e instalador desde el mismo build.

## Documentación

- `constitution.md`: restricciones estables y decisiones técnicas del proyecto.
- `specs/README.md`: flujo SDD, estructura de documentos y gates humanos.
- `specs/decisions/`: decisiones arquitectónicas aceptadas y su razonamiento.
- `specs/_templates/`: plantillas para especificar, planear, dividir y validar
  cada funcionalidad.
- `specs/archive/`: especificaciones de funcionalidades ya entregadas.
- `AGENTS.md`: reglas operativas para agentes de desarrollo.

## Flujo de trabajo

1. Aprobar `constitution.md`.
2. Crear `specs/<feature>/spec.md` y resolver todas las aclaraciones.
3. Aprobar la especificación (Gate 1).
4. Crear y aprobar el plan, modelo de datos y contratos (Gate 2).
5. Crear y aprobar las tareas test-first (Gate 3).
6. Implementar una tarea por vez (Gate 4).
7. Validar trazabilidad y ausencia de drift (Gate 5).

Las especificaciones son la fuente de verdad. El código debe ajustarse a ellas,
no al contrario.
