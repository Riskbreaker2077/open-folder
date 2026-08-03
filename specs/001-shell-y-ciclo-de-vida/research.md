# Investigación técnica: ventana inicial y ciclo de vida

Status: Complete
Version: 1.0.0
Last updated: 2026-08-03

## Objetivo

Resolver las decisiones técnicas necesarias para implementar
`specs/001-shell-y-ciclo-de-vida/spec.md` sin dejar preguntas abiertas para la
fase de tareas.

## R-1: Integración con HFS 3

### Decisión

Empaquetar HFS 3 v3.2.2 como ejecutable inmutable, con checksum SHA-256 y
licencia. Open Folder generará una configuración por instancia y lo iniciará
con `--cwd <directorio-de-instancia>`. No utilizará la API administrativa ni
plugins.

### Evidencia

- La release estable observada el 2026-08-03 es HFS 3.2.2:
  https://github.com/rejetto/hfs/releases/tag/v3.2.2
- HFS admite `--cwd`, `--config`, configuración por archivo y una raíz VFS
  enlazada directamente a una carpeta física:
  https://github.com/rejetto/hfs/blob/main/config.md
- La documentación de la VFS confirma que una carpeta real puede ser la raíz y
  que el frontend no la modifica sin permisos explícitos:
  https://github.com/rejetto/hfs/wiki/Virtual-file-system
- Aunque HFS expone APIs REST, no son necesarias para este alcance:
  https://github.com/rejetto/hfs/wiki/APIs

### Consecuencias

- Se reduce la superficie administrativa: configuración antes del arranque,
  health check HTTP de solo lectura y control directo del proceso.
- La versión y el checksum se actualizan únicamente mediante una feature
  aprobada y pruebas de compatibilidad.

## R-2: Una o varias interfaces privadas

### Decisión

Representar el servicio como un grupo de una instancia HFS por cada interfaz
IPv4 privada aprobada. Cada instancia escucha solamente en su dirección local,
usa la misma carpeta física y el mismo puerto externo. La aplicación considera
el grupo listo cuando todas las instancias esperadas responden.

### Alternativas descartadas

- Escuchar en `0.0.0.0`: incumple la restricción constitucional de interfaces
  aprobadas.
- Proxy HTTP propio delante de HFS: añade una segunda implementación de red
  expuesta y reduce el beneficio de heredar el comportamiento probado de HFS.
- Una sola interfaz primaria: no cumple AC-7, que exige alternativas
  utilizables cuando existen varias redes privadas.

### Evidencia

HFS solo ofrece una propiedad `listen_interface` por instancia y la solicitud
para seleccionar varias direcciones continúa abierta:
https://github.com/rejetto/hfs/issues/793

### Límites de selección

Se admiten adaptadores activos cuyo perfil de Windows sea `Private` y cuya
dirección IPv4 sea RFC1918. Se excluyen loopback, túneles, adaptadores virtuales,
APIPA, interfaces públicas y direcciones sin puerta de enlace. Una ruta de
selección pura y determinista elige la principal por métrica y luego por índice.

## R-3: Alias `.local`

### Decisión

Usar P/Invoke sobre `DnsServiceRegister`/`DnsServiceDeRegister` de `dnsapi.dll`.
Se registrará `_http._tcp.local` por interfaz con el hostname
`<alias>.local`, la IPv4 seleccionada y el puerto externo. El registro vive lo
mismo que el proceso de Open Folder.

### Evidencia

Microsoft documenta que `DnsServiceRegister` está disponible desde Windows 10,
es asíncrona y desregistra automáticamente al terminar el proceso:
https://learn.microsoft.com/en-us/windows/win32/api/windns/nf-windns-dnsserviceregister

`DNS_SERVICE_INSTANCE` permite indicar hostname, IPv4, puerto e índice de
interfaz:
https://learn.microsoft.com/en-us/windows/win32/api/windns/ns-windns-dns_service_instance

### Alternativa descartada

`Makaretu.Dns.Multicast` evitaría P/Invoke, pero su paquete estable más reciente
es de 2019. No se añade una dependencia de red sin mantenimiento cuando Windows
ya ofrece la capacidad:
https://www.nuget.org/packages/Makaretu.Dns.Multicast

### Degradación

Un fallo de publicación o resolución del alias no impide compartir por IP. La
interfaz marca el alias como no disponible y conserva las direcciones IP.

## R-4: Persistencia y detección de huérfanos

### Decisión

Guardar preferencias en JSON versionado dentro de
`%LOCALAPPDATA%\OpenFolder\settings.json`, mediante escritura atómica
temporal-reemplazo. Guardar el grupo de procesos en `engine-lease.json` con PID,
hora de inicio, ruta, checksum, interfaz, puerto y token de instancia.

Un proceso solo se considera propio cuando coinciden PID, hora de inicio, ruta
canónica del ejecutable, checksum fijado y datos del lease. Si alguna validación
falla, no se termina.

## R-5: Operaciones de archivos

### Decisión

Implementar las operaciones con `System.IO` asincrónico y una capa de
confinamiento que canonicaliza origen y destino, rechaza reparse points y vuelve
a validar antes de publicar el resultado. Las copias se escriben primero con un
nombre temporal reservado y se renombran atómicamente al completarse.

La eliminación usa la Papelera de Windows mediante una API del sistema. Si la
Papelera no acepta el elemento, no existe fallback a borrado permanente.

## R-6: Stack, estructura y dependencias

### Decisión

- C# 14, .NET 10 LTS, WPF y `System.Text.Json`.
- Un proyecto `OpenFolder.Core` sin UI para reglas y servicios comprobables.
- Un proyecto `OpenFolder.App` para composición, WPF e interoperabilidad Windows.
- Pruebas unitarias e integración separadas.
- Ningún paquete NuGet de producción en esta feature; solo APIs incluidas en
  .NET y Windows.

La documentación oficial de .NET clasifica .NET 10 como LTS y WPF como
tecnología de escritorio para Windows:

- https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
- https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/

## R-7: Comprobación de disponibilidad

### Decisión

El arranque dispone de un presupuesto total de 5 segundos. Para cada instancia:

1. reservar el puerto de forma coordinada;
2. iniciar HFS sin consola;
3. sondear por HTTP la raíz usando su IP exacta;
4. exigir estado exitoso y una marca de respuesta compatible con HFS;
5. publicar direcciones solo después de liberar la reserva y confirmar todas las
   instancias.

La reserva reduce, pero no elimina, la carrera por el puerto. Si HFS reporta
colisión durante el arranque, el grupo completo se detiene y se intenta una sola
vez con el siguiente puerto disponible.

## Riesgos de investigación

| Riesgo | Resultado |
|---|---|
| Tablets que no resuelven mDNS | IP visible y copiable siempre; matriz E2E real antes de release |
| Cambios del esquema HFS | Fixture contractual probado contra 3.2.2; actualización separada |
| Varias instancias sobre una carpeta | Solo lectura remota; prueba concurrente y límite inicial de interfaces |
| Enlaces/junctions y carreras de rutas | Rechazo de reparse points y validación antes de la promoción atómica |
| Licencia GPL-3.0 de HFS | Binario separado, avisos y código fuente/oferta correspondiente en distribución |

## Preguntas abiertas

Ninguna. Las incertidumbres de compatibilidad restantes son riesgos verificables,
no decisiones de producto.
