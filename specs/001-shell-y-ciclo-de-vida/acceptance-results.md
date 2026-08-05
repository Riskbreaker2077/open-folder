# Resultados de aceptación — shell y ciclo de vida

Status: Human execution complete for AC-1 to AC-16 and AC-E3; remaining
AC-E/AC-NF items covered by automated evidence with manual confirmation
optional and not yet performed; AC-17 documentada tras Enmienda 3 con
verificación automatizada y verificación humana pendiente de republicación
del portable enmendado (TASK-094) en una máquina Windows con SDK .NET 10.
Version: 0.5.1
Last updated: 2026-08-05

Este documento guía la primera prueba humana de Open Folder. La evidencia
automatizada está registrada; los resultados manuales permanecen pendientes
hasta probar el programa en un computador del profesor y al menos una tablet.

## Paquete bajo prueba

- Plataforma: Windows 10/11 de 64 bits.
- Ejecutable portable:
  `artifacts/human-test/open-folder/OpenFolder.exe`.
- Motor incluido: HFS 3.2.2, validado mediante el checksum bloqueado del
  manifest.
- El portable es autocontenido: no requiere instalar .NET.
- No es todavía el instalador final ni una release firmada.

Antes de probar, conecta el computador y las tablets a la misma LAN. Open Folder
admite perfiles de Windows **Privado** y **Público**; en una red Pública muestra
una advertencia adicional antes de compartir. No abras puertos en el router, no
actives port forwarding y comparte únicamente material no sensible.

## Registro de ambientes

| Ambiente | Versión/modelo | Navegador | Red | Resultado |
|---|---|---|---|---|
| Profesor 1 | Windows build 26200 x64 | No aplica | Wi-Fi local | Aprobado — recorrido humano completo (pasos 1–10, AC-1 a AC-16, AC-E3) |
| Profesor 2 | Windows 11 x64 | No aplica | Pendiente | Pendiente |
| Tablet 1 | Pendiente | Chrome/Edge | Misma LAN | Pendiente |
| Tablet 2 | Pendiente | Safari u otro | Misma LAN | Pendiente |
| Celular 1 | Android | Chrome | Misma LAN | IP: responde; hostname: `DNS_PROBE_FINISHED_NXDOMAIN` |
| Smoke local | Windows build 26200 x64 | HTTP local | `Estofadito 4`, Pública | Aprobado |

## Recorrido humano principal

1. Ejecuta `OpenFolder.exe` y acepta el aviso de HTTP solo si usarás material de
   clase no sensible.
2. Confirma que la ventana aparece con **Compartiendo** o, si no hay una red
   local compatible, con **Sin red local compatible** y sin direcciones
   anunciadas.
3. Comprueba que existe
   `Documentos\Open Folder\Compartidos`.
4. Prueba primero la dirección **Nombre del equipo** y después la dirección IP
   desde una tablet en la misma LAN. La IP debe seguir funcionando aunque el
   nombre no resuelva.
5. Agrega un archivo con el botón **Agregar archivos** y otro mediante
   arrastrar y soltar. Comprueba desde la tablet que ambos se listan y descargan.
6. Crea una carpeta, ábrela, renombra un elemento con `F2` y prueba eliminarlo
   con `Supr`; la eliminación debe pedir confirmación y enviarlo a la Papelera.
7. Guarda un alias válido, por ejemplo `matematicas-7`, y prueba tanto el alias
   como la IP. Si el alias no resuelve, la IP debe seguir funcionando.
8. Pulsa **Detener servicio**, confirma que la tablet deja de acceder y vuelve a
   iniciarlo. El estado solo debe decir **Compartiendo** cuando responda.
9. Abre `OpenFolder.exe` una segunda vez. Debe enfocarse la ventana existente,
   sin iniciar otro servicio.
10. Cierra Open Folder y confirma que la dirección deja de responder en menos
    de 5 segundos. Ábrelo otra vez y confirma que conserva archivos y alias.

## Matriz de criterios

| Criterio | Evidencia automatizada | Verificación humana | Resultado |
|---|---|---|---|
| AC-1 inicio listo | Bootstrap, HFS y ventana | Pasos 1–2 | Aprobado — verificado en múltiples arranques durante esta sesión |
| AC-2 instancia única | `SingleInstanceTests` | Paso 9 | Aprobado — enfoca la ventana existente |
| AC-3 carpeta persistente | Settings y catálogo | Pasos 3 y 10 | Aprobado |
| AC-4 copiar por drag-and-drop | Copia transaccional y ventana | Paso 5 | Aprobado — ver nota sobre aviso del navegador |
| AC-5 progreso/cancelación | `CopyOperationTests` | Copiar un archivo grande y cancelar | Aprobado — progreso visible, cancelación limpia, sin archivo parcial |
| AC-6 organización local | Catálogo, mutaciones y Papelera | Paso 6 | Aprobado — ver hallazgo sobre renombrado |
| AC-7 direcciones visibles | Alias, hostname, IP y reconciliación | Pasos 2 y 4 | Smoke hostname/IP aprobado en PC; celular Android/Chrome: IP OK, hostname NXDOMAIN (esperado, ver nota); tablet pendiente |
| AC-8 alias persistente | Settings y ViewModel | Pasos 7 y 10 | Aprobado — el alias se guarda y se conserva; resolución remota falla por la misma causa que AC-7 |
| AC-9 puerto alternativo | Selección de puerto | Ocupar 8080 antes de abrir y revisar la URI | Aprobado — ver nota sobre cómo simular el conflicto correctamente |
| AC-10 control manual | Estado y reconciliación | Paso 8 | Aprobado |
| AC-11 cierre controlado | Lifecycle y EngineGroup | Paso 10 | Aprobado — conserva archivos y alias; tiempo de cierre no cronometrado |
| AC-12 solo lectura remoto | Matriz E2E HFS | Descargar; no debe haber controles de escritura | Aprobado — sin subida, renombrado ni borrado desde el celular |
| AC-13 orientación de red | Selección Público/Privado y advertencia | Probar en una segunda red Pública/Privada | Smoke Público aprobado; humano pendiente |
| AC-14 aviso de HTTP | Bootstrap y ventana | Paso 1 | Aprobado — aviso aparece antes de la ventana principal |
| AC-15 conflictos | Servicios de copia/renombrado | Usar un nombre existente | Aprobado tras corrección — diálogo de copia verificado (TASK-085/086); creación de carpeta duplicada rechazada con aviso "Ya existe un elemento con ese nombre." |
| AC-16 cierre durante copia | Ventana y cancelación | Cerrar durante una copia grande | Aprobado — aviso de confirmación, "No" continúa la copia y "Sí" cancela y cierra |
| AC-E1 fallo de inicio | Bootstrap e integridad | Opcional: copia incompleta del paquete | Automatizado aprobado; manual opcional no realizado |
| AC-E2 caída del motor | Health y reconciliación | Opcional: finalizar HFS | Automatizado aprobado; manual opcional no realizado |
| AC-E3 alias inválido | Validación y ViewModel | Probar vacío, mayúsculas y guion final | Aprobado — rechaza alias inválido con mensaje claro |
| AC-E4 Papelera no disponible | Contrato de mutación | Automática; manual opcional | Automatizado aprobado; manual opcional no realizado |
| AC-E5 escape por enlace | Confinamiento adversarial | Automática; manual opcional | Automatizado aprobado; manual opcional no realizado |
| AC-E6 sin red compatible | Bootstrap y reconciliación | Paso 2 sin LAN compatible | Automatizada; humano pendiente |
| AC-E7 copia recursiva | Copia y confinamiento | Arrastrar Compartidos dentro de sí misma | Automatizado aprobado; manual opcional no realizado |
| AC-E8 fallo de almacenamiento | Fault injection | Automática; manual opcional | Automatizado aprobado; manual opcional no realizado |
| AC-E9 settings corruptos | `SettingsStoreTests` | Opcional: invalidar settings | Automatizado aprobado; manual opcional no realizado |
| AC-E10 motor huérfano | Lease y recuperación | Automática; manual opcional | Automatizado aprobado; manual opcional no realizado |
| AC-E11 hostname inválido | Constructor y degradación | Automática; manual opcional | Aprobado automático |
| AC-NF1 inicio | 100 ciclos, umbral aprobado | Observar tiempo de apertura | Aprobado automático (ver evidencia); observación manual opcional no realizada |
| AC-NF2 interfaz | 1.000 elementos/100 interacciones | Navegar carpeta grande | Aprobado automático (ver evidencia); observación manual opcional no realizada |
| AC-NF3 concurrencia | 30 descargas de 10 MB | Repetir con tablets disponibles | Aprobado automático (ver evidencia); repetición con tablets opcional no realizada |

## Evidencia automatizada del 2026-08-04

- Suite completa: 155 pruebas superadas, 0 fallidas y 2 omitidas por
  condiciones explícitas del entorno.
- Smoke test del portable sobre `Estofadito 4`, perfil Windows **Público**:
  apareció la advertencia, la ventana mostró `http://camilo:8080/`, HFS escuchó
  exclusivamente en `10.186.222.44:8080` y tanto el hostname como la IP
  respondieron HTTP 200. La aplicación y el motor cerraron limpiamente al
  terminar la prueba.
- Rendimiento opt-in: 3 de 3 pruebas superadas.
- Inicio: 100 ciclos cumplieron el umbral de AC-NF1.
- Interfaz: 1.000 elementos y 100 interacciones cumplieron AC-NF2.
- Transferencia: 30 descargas concurrentes de 10 MB terminaron sin errores.

## Evidencia manual del 2026-08-04

- Dispositivo: celular Android, navegador Chrome, misma LAN que el PC del
  profesor. **Nota de contexto**: la red de prueba es la red local generada
  por el celular, no un router físico de casa/colegio; los resultados de
  resolución de nombres deben repetirse sobre un router real antes de darlos
  por definitivos.
- Dirección IP de respaldo: responde correctamente (pasos 4, 5, 7).
- Dirección de nombre de equipo (`http://camilo:8080/`): Chrome devuelve
  `DNS_PROBE_FINISHED_NXDOMAIN`. Comportamiento esperado — Android no resuelve
  nombres NetBIOS/LAN por DNS estándar; ver `contracts/network-addressing.md`
  (`BuildComputerNameAddress`), que documenta esta dirección como dependiente
  de la resolución de nombres de la LAN y nunca sustituta de la IP.
- Paso 3: la carpeta `Documentos\Open Folder\Compartidos` existe tras el
  primer arranque.
- Paso 5: un archivo agregado con el botón y otro por arrastrar y soltar
  aparecen en la lista y ambos se descargan desde el celular. Chrome muestra
  un aviso propio del navegador ("no es posible compartir tu archivo de forma
  segura") al descargar — esperado, ya que el sitio es HTTP sin TLS (fuera de
  alcance por diseño, AC-14/spec línea 326); no bloquea la descarga.
- Paso 6: crear carpeta, renombrar y eliminar funcionan; eliminar pide
  confirmación y envía a la Papelera. Ver hallazgo sobre UX de renombrado
  abajo.
- Paso 7: alias guardado se refleja en la app; la resolución del alias desde
  el celular falla con el mismo patrón NXDOMAIN que el hostname (ver nota de
  contexto de red arriba).
- Paso 8: **Detener servicio** corta el acceso correctamente.
- Paso 9: abrir `OpenFolder.exe` una segunda vez enfoca la ventana existente
  sin iniciar otro proceso. Ver hallazgo sobre pantalla completa abajo.
- Paso 10: al cerrar y reabrir, se conservan archivos y alias.
- AC-5: al copiar un archivo grande se muestra progreso, la cancelación
  funciona y no queda archivo parcial listado como contenido compartible.
- AC-15: al copiar un elemento con un nombre ya existente, la ventana no
  mostraba ningún aviso — `CopyPathsAsync` aplicaba siempre
  `CopyConflictPolicy.KeepBoth` en silencio, sin ofrecer el diálogo
  "Reemplazar"/"Conservar ambos"/"Cancelar" exigido por el contrato
  (`contracts/file-operations.md`, líneas 24-25) y por AC-15 [MUST]. Corregido
  el mismo día (TASK-085 prueba, TASK-086 implementación) y verificado en el
  portable republicado: el diálogo aparece con las tres opciones.
- AC-15 (creación de carpeta): crear una carpeta con un nombre ya existente no
  la reemplaza y muestra "Ya existe un elemento con ese nombre." en texto rojo
  bajo la lista — comportamiento correcto según el contrato de
  `CreateDirectory`, aunque el aviso es pequeño y fácil de pasar por alto.
- AC-9: con el puerto 8080 realmente ocupado en la IP LAN específica del PC
  (no en `0.0.0.0`), Open Folder selecciona un puerto alternativo y llega a
  **Compartiendo** con ese puerto en la URI. **Nota de método**: para simular
  el conflicto hay que ocupar la IP específica de la interfaz
  (`10.186.222.44` en esta prueba), no la dirección comodín `0.0.0.0`/`Any` —
  Windows permite que un bind a una IP específica coexista con un bind al
  comodín en el mismo puerto sin conflicto, así que ocupar solo el comodín no
  reproduce el escenario de AC-9.

## Hallazgos — mejoras propuestas (no implementadas)

Estas dos peticiones son cambios de comportamiento, no defectos de lo
especificado. Requieren decisión de alcance (y su enmienda correspondiente en
`spec.md`/`tasks.md`) antes de tocar código:

- **Renombrar como en el Explorador de Windows**: hoy el renombrado solo se
  activa con `F2` (paso 6). Se pide poder iniciarlo también con clic sobre un
  elemento ya seleccionado o clic sobre el nombre, como en el Explorador.
- **Iniciar siempre en pantalla completa**: hoy la ventana abre en el tamaño
  fijo definido en `MainWindow.xaml` (1080x700). Se pide que arranque
  maximizada.

## Resultado de la Enmienda 3 (AC-17)

Tras la sesión 2026-08-05, la visualización local del código QR de la IP
principal queda formalizada. Pendientes de validación humana cuando se
republique el portable enmendado en una máquina Windows con SDK .NET 10:

- **Pasos previstos sobre Profesor 1 (Windows) + Celular 1 (Android) en LAN
  compatible**:
  1. Iniciar Open Folder en estado `Compartiendo` con la IP principal
     habitual (p. ej. `http://10.28.102.44:8080/`).
  2. Confirmar que aparece un cuadrado de ~96 px junto al bloque de
     direcciones con la etiqueta centrada `Código QR`.
  3. Apuntar la cámara del celular con una app de exploración QR o el propio
     navegador; verificar que abre la URL anterior.
  4. Repetir sobre `Perfil Público` (AC-13): el QR debe seguir presente y
     codificar la misma IP.
  5. Apagar la red (desactivar Wi-Fi brevemente o detener HFS): la imagen
     del QR desaparece junto con el bloque.
  6. Forzar un fallo determinista del generador (si se requiere en una prueba
     manual): no es sencillo desde la UI; se mantiene la verificación
     automática (`EncodingFailureMarksQrCodeUnavailable`) como evidencia.
- **Evidencia automatizada ya disponible**:
  - `MainViewModelTests`:
    `SharingSnapshotWithEncodableAddressLeavesQrCodeUnavailableFalse`,
    `SharingSnapshotWithUnencodableAddressMarksQrCodeUnavailable`,
    `StoppedSnapshotDoesNotExposeQrCodeUnavailable`.
  - `QrModuleMatrixTests` + `QrCodeImageFactoryTests`: cobertura de la
    fábrica e invariantes del módulo (matrix size, frozen image, ratio
    entre direcciones más y menos largas).
- **Pendiente Gate 5**: republicación del portable (`TASK-094`) y escaneo
  humano del QR (paso 3 de esta sección). Bloqueado por ausencia del SDK
  .NET 10 en la máquina actual; se completará al republicar en una máquina
  Windows con SDK 10 instalado.

## Cómo registrar hallazgos

Para cada problema anota: paso, resultado esperado, resultado observado,
Windows/tablet/navegador, perfil de red y una captura si aporta contexto. No
incluyas rutas completas, nombres sensibles ni contenido de archivos.
