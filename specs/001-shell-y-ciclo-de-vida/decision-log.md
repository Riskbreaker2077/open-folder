# Registro de decisiones de la feature 001

## 2026-08-03 — Gate 1

- Spec v1.0.0 aprobada.
- La ventana principal no se crea cuando el motor falla durante bootstrap.

## 2026-08-03 — Preparación de Gate 2

- HFS fijado inicialmente en v3.2.2.
- Una instancia HFS por interfaz privada aprobada evita escuchar en interfaces
  no autorizadas y mantiene todas las direcciones alternativas utilizables.
- El alias usa DNS-SD/mDNS nativo de Windows; la IP es fallback obligatorio.
- Configuración por archivo y health check público; sin API administrativa.
- Persistencia JSON atómica y lease con verificación fuerte de propiedad.
- Sin paquetes NuGet de producción adicionales.

## 2026-08-03 — Gate 2

- Plan técnico v1.0.0 aprobado por el responsable del proyecto.
- Modelo aprobado y contratos v1.0.0 marcados `LOCKED`.
- Se habilita la Fase 3; cualquier cambio posterior de contrato requiere una
  enmienda SDD antes de modificar código.

## 2026-08-04 — TASK-054: evaluación de rendimiento

- La suite de rendimiento se ejecutó en Release con .NET SDK 10.0.302 y el
  artefacto HFS 3.2.2 fijado.
- Inicio: la prueba de 100 ciclos cumplió AC-NF1 (al menos 95 de 100 ciclos por
  debajo de 5 segundos); duración total de la prueba: 3 min 51 s.
- Interfaz: la carga de 1.000 elementos y al menos 95 de 100 interacciones
  cumplieron los límites de 5 segundos y 200 ms de AC-NF2; duración total de la
  prueba: 668 ms.
- Descargas: 30 clientes descargaron simultáneamente 10 MB cada uno sin errores
  del servidor; duración total de la prueba: 2 s.
- No se identificó un cuello que incumpliera los umbrales aprobados. Por tanto,
  no se modificó código de producción; la medición posterior no aplica y se
  conserva esta línea base para detectar regresiones.

## 2026-08-04 — Enmienda 1: perfiles Windows Público y Privado

- El responsable indicó que limitar la operación al perfil Windows `Private`
  fue un error de especificación y aprobó formalmente la enmienda después de
  revisar su impacto.
- Se admiten `Private` y `Public` solo cuando la interfaz está activa, es física,
  tiene IPv4 RFC1918 y puerta de enlace.
- Una selección con perfil `Public` exige advertencia local antes de mostrar la
  ventana. No se modifica el perfil, firewall, router, UPnP ni port forwarding.
- Se mantienen el binding por IPv4 exacta, el acceso remoto de solo lectura y
  todas las restricciones LAN-only.
- `NoPrivateNetwork` permanece como identificador interno legado; la UI usa
  “Sin red local compatible”.

## 2026-08-04 — Enmienda 2: dirección por nombre del equipo

- El responsable aprobó mostrar una URI automática basada en el nombre estándar
  del computador Windows.
- La dirección no es editable ni persistente y usa siempre el puerto externo
  elegido por la aplicación.
- Se presenta como alternativa dependiente de la resolución de nombres de la
  LAN; no se promete que funcione en todos los routers o tablets.
- La IP continúa siendo el respaldo obligatorio y el alias `.local` permanece
  independiente.
- No se modifica DNS, firewall, router, perfil de red ni el modelo remoto de
  solo lectura.

## 2026-08-05 — Enmienda 3: visualización local del código QR

- El responsable aprobó mostrar localmente un código QR de la dirección IP
  principal mientras el servicio esté compartiendo.
- Solo se codifica la IP principal. Las direcciones por alias y nombre del
  equipo permanecen en texto porque su disponibilidad depende de la red y un QR
  estático no puede reflejar sus fallos.
- Si la generación falla o la URI no es codificable, la imagen se omite y la
  UI muestra el marcador "QR no disponible" bajo la etiqueta "Código QR"
  centrada.
- El QR se genera en local sin red ni telemetría. Ningún cliente remoto
  recibe la imagen ni la URL.
- Única dependencia añadida: `QRCoder` 1.8.0 (MIT, sin componentes nativos).
  Se conserva el rechazo explícito a frameworks MVVM, DI, logger, ORM y
  cliente mDNS; no se han introducido más paquetes NuGet de producción.
- Trazabilidad: la funcionalidad ya existía como código antes de esta
  enmienda. Esta decisión formaliza su alcance, etiqueta visible, marcador
  de fallo y dependencia; las tareas en `tasks.md` cubren el cierre y la
  verificación de build/tests.

## 2026-08-05 — Enmienda 4: mDNS con nombre real del equipo

- El responsable aprobó publicar el servicio DNS-SD/mDNS usando el nombre
  real del equipo como `hostName`, abandonando la publicación con el alias
  personalizable.
- Causa raíz verificada por la matriz del HANDOFF (sesión 2026-08-04/05):
  el responder nativo de Windows (Dnscache) solo contesta consultas `A`
  para el nombre real del equipo. Publicar un nombre inventado (como
  `<alias>.local`) devuelve éxito de `DnsServiceRegister` y de
  `DnsServiceConstructInstance`, pero el navegador de una tablet nunca
  resuelve la URI; `DnsServiceRegister` produce un falso positivo.
- Cambios:
  - Contrato `network-addressing.md` § `PublishAlias` se renombra
    `PublishHostName` y pasa a usar `hostName = <computername>.local`,
    con instancia `Open Folder-<computername>._http._tcp.local` para
    reducir huérfanos observados.
  - El alias personalizable deja de publicarse y de aparecer en la UI. Su
    valor sigue siendo válido y persistente en `settings.json` por
    compatibilidad con archivos previos (campo heredado, sin efecto).
  - El editor del alias en la ventana principal se elimina (AC-X4).
  - `RuntimeSnapshot` conserva `aliasAddress` (siempre `null` tras la
    enmienda) y `aliasStatus` por compatibilidad, y añade `mdnsAddress`
    como la URI resuelta.
- No se modifica DNS, firewall, router, perfil de red ni el modelo
  remoto de solo lectura. No se introducen nuevas dependencias ni código
  nativo. La causa ambiental anterior (Chromium robando el socket UDP
  5353) deja de ser relevante para esta dirección porque el registro
  mismo es ahora del nombre real del equipo.

## 2026-08-05 — Enmienda 5: responder mDNS propio y regreso del alias

- El responsable aprobó que la aplicación aloje su **propio responder mDNS**
  y que el alias personalizable vuelva a ser una dirección publicada y
  visible.
- Causa raíz medida el 2026-08-05 (registrada en `HANDOFF-mdns-debug.md`),
  que corrige y completa el diagnóstico de la Enmienda 4:
  - Las tablets Android emiten *legacy unicast queries*: consultas mDNS
    desde un puerto efímero (distinto de 5353) dirigidas a 224.0.0.251.
    RFC 6762 §5.1 exige responderlas por **unicast al puerto de origen**.
  - Medición en el equipo del profesor: ante una consulta de ese tipo,
    Windows (Dnscache) responde **siempre por multicast y nunca por
    unicast**. En redes que filtran multicast entre clientes (hotspot con
    AP isolation, routers escolares con *client isolation*) la respuesta
    jamás llega a la tablet. Esto explica por qué la dirección IP siempre
    funcionó (unicast) y ninguna dirección por nombre lo hizo.
  - Verificación positiva: con un responder propio que contesta por
    unicast, una tablet real resolvió y abrió `http://aula.local:8080/`
    en 11 ms sobre el mismo hotspot donde `camilo.local` fallaba.
- Consecuencia sobre la Enmienda 4: sigue siendo correcta y necesaria
  (el registro `A` de un nombre inventado no existe para Dnscache), pero
  **no es suficiente**. La dirección por nombre del equipo solo funciona
  en redes que no filtran multicast.
- Cambios aprobados:
  - La aplicación responde consultas mDNS `A` para `<alias>.local` y
    `<computername>.local` sobre cada interfaz aprobada, con respuesta
    unicast a consultas legacy y multicast a las normales.
  - El alias personalizable vuelve a publicarse, a ser editable y a
    aparecer en la UI. AC-X4 deja de ser `[WONT]`.
  - La publicación DNS-SD nativa (Enmienda 4) se conserva sin cambios:
    ambos mecanismos coexisten.
- Seguridad y límites: el responder escucha únicamente en interfaces
  aprobadas (constitución §5.1), responde solo con las IPv4 aprobadas y
  solo a los dos nombres propios; ignora cualquier otra consulta y nunca
  reenvía, registra contenido ni consulta hacia afuera. Si el socket 5353
  no puede abrirse (p. ej. acaparado por un navegador Chromium), la
  dirección por nombre se declara `Unavailable` y la UI muestra la IP, sin
  fingir disponibilidad (constitución §3.7).
- Sin dependencias nuevas: `System.Net.Sockets` de la BCL. Se mantiene el
  rechazo a frameworks MVVM, DI, logger y a una librería mDNS de terceros.
- No se modifica DNS, firewall, router, perfil de red, ni el modelo remoto
  de solo lectura. No se usan plugins de HFS: el problema es de resolución
  de nombres en la red, no de HTTP.
- Nota de saneamiento: esta entrada sustituye un bloque duplicado de la
  Enmienda 3 que había quedado pegado por error al final de la Enmienda 4.

## 2026-08-10 — Gate 5

- El responsable aprobó Gate 5 después de revisar la auditoría, la matriz de
  aceptación y el estado actual del repositorio.
- TASK-110 queda cerrada. La cuenta correcta de `spec.md` v1.6.0 es 32
  criterios `[MUST]` y 1 `[SHOULD]`; los conteos 31 y 33 eran errores
  documentales y no huecos de implementación.
- Las verificaciones humanas adicionales de QR/mDNS permanecen registradas
  como evidencia opcional y no bloquean el cierre aprobado.
