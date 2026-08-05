# Código QR de la dirección IP

Status: Approved — Gate 1 passed
Version: 0.1.0
Last updated: 2026-08-05

## Overview

La ventana principal ya muestra al profesor la dirección con la que los
estudiantes pueden conectarse. Escribir esa dirección a mano en cada tablet es
lento y propenso a errores. Esta feature agrega un código QR, visible en la
ventana principal mientras el servicio está compartiendo, que codifica la IP
de respaldo actual para que los estudiantes lo escaneen y abran el navegador
directamente en esa dirección.

## Corrected assumptions

- Roles: el QR es visible únicamente para el profesor/operador local en la
  ventana principal. Los estudiantes no obtienen ninguna capacidad nueva: solo
  escanean con su propio dispositivo lo que ya podrían haber escrito a mano.
- Data ownership: el QR no introduce datos nuevos ni un almacenamiento
  propio; se deriva exclusivamente de `PrimaryIpAddress`, ya calculado por el
  snapshot de runtime existente (feature 001).
- Error behavior: si no existe una IP de respaldo válida (estados distintos de
  `Sharing`, o `Sharing` sin `PrimaryIpAddress` resuelta) no se muestra ningún
  QR, ni un QR vacío o roto. Nunca se muestra un QR que apunte a una dirección
  no funcional.
- Integration: no se agregan endpoints, cambios al motor HFS ni tráfico de
  red nuevo. Es una representación visual, del lado del cliente WPF, de un
  dato que ya existe en `RuntimeSnapshot`.
- Scope: el QR codifica siempre la IP de respaldo (`PrimaryIpAddress`), nunca
  el alias `.local` ni ninguna dirección alternativa. Se muestra
  automáticamente mientras el estado es `Sharing`; no hay botón para
  mostrar/ocultarlo en esta iteración.
- Performance: la generación y actualización del QR no debe introducir
  bloqueos perceptibles de la interfaz ni interferir con el ciclo de
  reconciliación de red (health check cada 2 s).

## User stories

Como profesor, quiero ver un código QR con la dirección del servidor en la
ventana principal para que los estudiantes lo escaneen con su tablet y abran
el navegador directamente, sin tener que escribir la dirección a mano.

## Boundaries

### Always do

- Generar el QR únicamente a partir de `RuntimeSnapshot.PrimaryIpAddress` ya
  validada por el snapshot existente; no calcular ni derivar una dirección
  propia.
- Ocultar el QR (sin placeholder roto) cuando no exista una IP de respaldo
  válida para el estado actual.
- Regenerar el QR cuando la IP de respaldo cambie mientras el servicio sigue
  compartiendo.

### Ask first

- Introducir dependencias, plugins o servicios nuevos.
- Cambiar permisos, exposición de red o clasificación de datos.
- Ampliar el alcance más allá de los criterios aprobados.

### Never do

- Contradecir `constitution.md`.
- Codificar en el QR cualquier dato distinto de la URL de la IP de respaldo
  (sin credenciales, tokens, alias ni rutas internas).
- Añadir comportamiento no cubierto por un criterio.
- Modificar contratos pertenecientes a otra feature.

## Acceptance criteria

### AC-1: Mostrar QR mientras se comparte [MUST]

Given el estado del runtime es `Sharing` y existe una `PrimaryIpAddress` válida
When se abre o se refresca la ventana principal
Then se muestra un código QR que, al escanearse con un lector estándar,
resuelve exactamente a esa URL (mismo esquema, host y puerto que el texto
mostrado como IP de respaldo).

### AC-2: Actualización ante cambio de dirección [MUST]

Given el servicio está compartiendo y el QR es visible
When `NetworkReconciler` empuja un nuevo snapshot con una `PrimaryIpAddress`
distinta (por ejemplo, cambio de interfaz de red)
Then el QR se regenera para reflejar la nueva URL, sin que el profesor tenga
que reiniciar la aplicación ni la ventana.

### AC-E1: Sin dirección de respaldo disponible [MUST]

Given el estado del runtime es `Starting`, `Stopped`, `Error` o
`NoPrivateNetwork`
When se renderiza la ventana principal
Then no se muestra ningún código QR ni un contenedor de QR vacío o roto.

### AC-NF1: Generación no bloqueante [MUST]

Given una `PrimaryIpAddress` válida y disponible
When se genera o regenera el código QR
Then la operación no produce una congelación perceptible de la interfaz de
usuario (el hilo de UI permanece responsivo; la generación se completa en un
tiempo imperceptible para el usuario, del orden de decenas de milisegundos).

### AC-X1: Contenido limitado a la IP de respaldo [WONT]

Esta iteración no incluye codificar el alias `.local`, direcciones
alternativas, credenciales ni ningún otro dato en el QR. Razón: decisión
explícita de usar únicamente la IP de respaldo por compatibilidad de escaneo
y para no introducir secretos en un código compartido visualmente (ver
`constitution.md` §5.10).

### AC-X2: Sin exportación ni personalización [WONT]

Esta iteración no incluye exportar, imprimir, copiar como imagen ni
personalizar visualmente (logo, colores) el código QR. Razón: fuera del
alcance mínimo de "escanear y conectar"; se puede evaluar en una iteración
futura si se solicita explícitamente.

## Out of scope

- Exportar, imprimir o guardar el QR como archivo independiente.
- Personalización visual del QR (logo, colores, tamaño configurable).
- Codificar el alias `.local` o cualquier dirección distinta a la IP de
  respaldo.
- Botón para mostrar/ocultar el QR manualmente.
- Cualquier interacción remota iniciada por el escaneo más allá de que el
  navegador del estudiante abra la URL (ninguna capacidad nueva del lado
  servidor).

## Open questions

Ninguna pendiente.

## Gate 1

- [x] Todos los MUST son verificables independientemente.
- [x] No contiene decisiones de tecnología o implementación.
- [x] No quedan `[NEEDS CLARIFICATION]`.
- [x] Incluye errores y casos límite.
- [x] El alcance excluido es explícito.
- [x] Todo AC tiene prioridad MoSCoW.
- [x] Los NFR tienen umbrales medibles.
- [x] Aprobado por: Camilo Moreno, 2026-08-05
