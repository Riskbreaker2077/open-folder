# ADR-0001: Arquitectura base del MVP

Status: Accepted
Date: 2026-08-03
Decision makers: Responsable del proyecto y Codex

La decisión de distribución de este ADR fue sustituida el 2026-08-10 por
`adr-0002-licencia-y-distribucion.md`. Las demás decisiones siguen vigentes.

## Context

`open-folder` debe sentirse como una carpeta de Windows, funcionar sin Internet
y publicar material educativo hacia tablets mediante el navegador. Debe
reutilizar HFS 3 sin obligar al profesor a administrar dos aplicaciones ni
mantener un fork del motor.

## Decisions

### Plataforma e interfaz

El MVP soportará Windows 10/11 de 64 bits. La aplicación se construirá con C# 14,
.NET 10 LTS y WPF.

WPF se eligió porque el producto es exclusivamente Windows, necesita interacción
natural con Explorer y drag-and-drop, y debe poder publicarse como aplicación
autocontenida. Tauri no se usará en el MVP porque añadiría Rust, WebView2 y una
capa de interfaz web sin que exista un requisito multiplataforma.

### Motor HFS

HFS 3 se empaquetará como ejecutable interno y se ejecutará como proceso hijo
oculto de la aplicación:

1. `OpenFolder.exe` genera una configuración mínima y restringida.
2. Inicia el motor sin consola visible.
3. Comprueba su estado antes de mostrar “Compartiendo”.
4. Se comunica con él únicamente mediante loopback o archivos de configuración
   con permisos locales.
5. Detiene el proceso al cerrar la aplicación.

Los estudiantes acceden al frontend de archivos, nunca al panel administrativo.
HFS 3 conserva su identidad, licencia, versión y mecanismo de actualización; no
se copiará ni modificará su núcleo en el MVP.

### Red y dirección

La dirección inicial será `http://clase.local:8080`. El alias será
personalizable. La aplicación mostrará también la IP local equivalente.

El puerto 8080 se usará por defecto. Si está ocupado, se elegirá otro disponible
y todas las direcciones visibles se actualizarán antes de anunciar que el
servicio está listo.

### Transporte

El MVP utilizará HTTP dentro de la LAN para material educativo no sensible. Esta
decisión presupone:

- estudiantes en modo de solo lectura;
- ausencia de contraseñas o secretos enviados por el navegador;
- ausencia de subidas, borrado o administración remota;
- prohibición de compartir notas, expedientes, credenciales o datos personales;
- advertencia visible al profesor sobre el tipo de contenido permitido.

Una futura modalidad con información sensible o mutaciones remotas deberá
tramitar una enmienda y diseñar HTTPS con certificados confiables para las
tablets.

### Distribución

Cada release producirá dos formatos desde el mismo build:

- paquete portable autocontenido;
- instalador para uso habitual.

Ambos incluirán la misma versión verificada de HFS 3 y los avisos de licencia
aplicables.

## Consequences

### Positive

- Experiencia coherente con Windows y Explorer.
- No es necesario instalar .NET por separado en el computador del profesor.
- HFS puede actualizarse y validarse sin mantener un fork.
- Las tablets no necesitan instalar aplicaciones ni certificados para el MVP.

### Negative

- El MVP no será multiplataforma.
- HTTP no ofrece confidencialidad ni autenticación del servidor.
- El paquete será mayor al incluir .NET y HFS.
- Las redes que bloqueen mDNS deberán usar la dirección IP de respaldo.

## Revisit conditions

Esta decisión se revisará si aparece alguno de estos requisitos:

- soporte para macOS o Linux;
- intercambio de datos sensibles;
- autenticación desde tablets;
- subida o modificación remota;
- distribución institucional mediante certificados o administración centralizada;
- necesidad demostrada de modificar el núcleo de HFS 3.
