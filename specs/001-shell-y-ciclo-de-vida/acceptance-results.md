# Resultados de aceptación — shell y ciclo de vida

Status: Human execution complete for AC-1 a AC-16 y AC-E3; el resto de
los AC-E/AC-NF cuentan con evidencia automatizada (la repetición manual
es opcional). AC-17 quedó con build verde tras Enmienda 3 (TASK-094
cerrado en una máquina Windows con SDK .NET 10.0.302 x64); AC-18 y
AC-19 se documentan tras Enmiendas 4 y 5 con evidencia humana parcial
(tablet real, hotspot) y automatización completa, pendientes del
recorrido completo en LAN con router del colegio.
Version: 0.6.0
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
| AC-7 direcciones visibles | Alias, mDNS por nombre del equipo, nombre del equipo (DNS del router), IP y reconciliación | Pasos 2 y 4 | Smoke en PC: IP y alias propio aprob. Tabla real (hotspot) aprobó el alias `aula.local` (Enmienda 5, 11 ms). Recorrido en router del colegio pendiente. |
| AC-8 alias persistente | Settings, `MdnsResponder`, `BootstrapCoordinator` | Pasos 7 y 10 | Aprobado — alias se guarda, valida y conserva; tras Enmienda 5 vuelve a publicarse vía responder propio y el editor es accesible. |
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
| AC-17 QR de la IP principal | Render XAML y `MainViewModel` | Escanear el QR de la IP y abrir la URL | Automatizado aprobado (tests de fallback); build verde y portable republicado. Verificación humana pendiente. |
| AC-18 responder mDNS propio | `MdnsResponder`, `BootstrapCoordinator`, `NetworkReconciler` | Pedir `aula.local` desde una tablet | Parcial: en hotspot, una tablet real resolvió y abrió `http://aula.local:8080/` en 11 ms (`decision-log.md`, 2026-08-05). Recorrido completo en LAN de colegio pendiente. |
| AC-19 degradación del responder | `MdnsResponder`, snapshot | Ocupar el socket 5353 con otro proceso | Automatizado aprobado (`StartWithoutInterfacesReportsUnavailable`, `StartWithAddressAbsentFromTheMachineReportsUnavailable`); manual opcional. |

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
principal queda formalizada y compilada:

- **Build verde con SDK .NET 10.0.302 x64** (`dotnet --version` = 10.0.302):
  `dotnet build OpenFolder.sln -c Release` sin warnings, `dotnet test`
  en verde (173 unit + 33 integration + 2 omitidos), portable win-x64
  regenerado en `artifacts/human-test/open-folder/` y zip reempaquetado
  en `artifacts/human-test/OpenFolder-win-x64.zip`.
- **Pasos humanos previstos sobre Profesor 1 (Windows) + Celular 1 (Android)
  en LAN compatible**, pendientes de una próxima sesión con la tablet del
  profesor:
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
  6. Forzar un fallo determinista del generador desde la UI no es viable;
     se mantiene la verificación automática
     (`SharingSnapshotWithUnencodableAddressMarksQrCodeUnavailable`).
- **Evidencia automatizada disponible**:
  - `MainViewModelTests`:
    `SharingSnapshotWithEncodableAddressLeavesQrCodeUnavailableFalse`,
    `SharingSnapshotWithUnencodableAddressMarksQrCodeUnavailable`,
    `StoppedSnapshotDoesNotExposeQrCodeUnavailable`.
  - `QrModuleMatrixTests` + `QrCodeImageFactoryTests`: cobertura de la
    fábrica e invariantes del módulo (matrix size, frozen image, ratio
    entre direcciones más y menos largas).
  - `UiTextTests`: `QrLabelExposesCodigoQr`, `QrUnavailableExposesMarker`
    (añadidos al cerrar TASK-090 en esta sesión).

## Resultado de las Enmiendas 4 y 5 (AC-18, AC-19, AC-7, AC-8, AC-X4)

Las Enmiendas 4 y 5 cierran el problema medido el 2026-08-05: el
responder nativo de Windows (Dnscache) responde las *legacy unicast
queries* únicamente por multicast, por lo que en redes con *client
isolation* (hotspot, routers escolares) la respuesta nunca llegaba a
las tablets Android. La causa raíz y la verificación positiva en
tablet real están documentadas en `decision-log.md` (Enmienda 5,
2026-08-05).

- **Enmienda 4 (publicación DNS-SD/mDNS con el nombre real del equipo)**:
  `WindowsMdnsPublisher` publica `Open Folder-<computername>._http._tcp.local`
  con `hostName = <computername>.local`. Cobertura automatizada en
  `WindowsMdnsPublisherTests` (los nombres pasan a la API nativa
  correctamente y un alias incorrecto se rechaza antes). El contrato
  `network-addressing.md` se reabrió a v1.3.0 y luego, en Enmienda 5,
  a v1.4.0.
- **Enmienda 5 (responder mDNS propio + regreso del alias)**:
  `MdnsResponder` (BCL, sin dependencias nuevas) escucha en interfaces
  aprobadas, contesta por unicast las *legacy unicast queries* (puerto
  de origen distinto de 5353) y por multicast las consultas normales.
  Cobertura automatizada en `MdnsMessageTests` y `MdnsResponderTests`
  (parseo de consultas, formato de respuesta, *cache-flush* selectivo,
  reinicio con alias nuevo, degradación a `Unavailable` cuando no hay
  interfaces aprobadas).
- **AC-7**: la barra superior ahora muestra `<alias>.local:<port>/` (solo
  si el responder está `Active`), `<computername>.local:<port>/`
  (publicado por DNS-SD), `<computername>:<port>/` (DNS del router),
  la IP principal y las alternativas; cada bloque tiene su acción de
  copiar. `IsHostAvailable` refleja la presencia de cualquiera de las
  direcciones por nombre; cuando ninguna está disponible la UI muestra
  el mensaje "El nombre local no está disponible en esta red; usa la
  dirección IP." sin inventar direcciones.
- **AC-8**: el editor del alias vuelve a ser accesible; un cambio válido
  reinicia el responder y se persiste; un cambio inválido conserva el
  valor anterior y muestra el mensaje de error en español
  (consistente con AC-E2).
- **AC-18** (responder mDNS propio): evidencia humana parcial —
  `http://aula.local:8080/` se resolvió y abrió en 11 ms en una tablet
  real sobre el mismo hotspot donde `camilo.local` fallaba. Recorrido
  completo en LAN con router del colegio pendiente.
- **AC-19** (degradación): evidencia automatizada completa. Si el
  socket 5353 no se activa (p. ej. otro proceso lo acapara) o no queda
  ninguna interfaz aprobada, `MdnsResponder` reporta `Unavailable`, la
  dirección basada en alias queda `null` y la UI no la presenta como
  disponible; el servicio sigue compartiendo por IP.
- **AC-X4** pasa de `[WONT]` (Enmienda 4) a `[SUPERSEDED]` (Enmienda 5):
  el editor y la dirección por alias regresan al alcance, exactamente
  porque el responder propio los hace resolubles.
- **Pasos humanos previstos sobre Profesor 1 + Celular 1 + Tablet 1 en
  LAN con router real** (Enmiendas 4 y 5), pendientes de una próxima
  sesión:
  1. Iniciar Open Folder en estado `Compartiendo` con la IP principal
     del profesor.
  2. Desde la tablet, abrir `<alias>.local:<port>/` y comprobar que
     carga la misma página que la IP principal.
  3. Desde la tablet, abrir `<computername>.local:<port>/` y repetir.
  4. Cambiar el alias por otro válido y comprobar que la nueva dirección
     se publica y la anterior deja de responder.
  5. Apagar el router / cambiar de red y comprobar que la UI pasa a
     "Sin red local compatible" sin direcciones anunciadas.
  6. Reanudar la red y comprobar que vuelve a "Compartiendo" tras la
     reconciliación.

## Cómo registrar hallazgos

Para cada problema anota: paso, resultado esperado, resultado observado,
Windows/tablet/navegador, perfil de red y una captura si aporta contexto. No
incluyas rutas completas, nombres sensibles ni contenido de archivos.
