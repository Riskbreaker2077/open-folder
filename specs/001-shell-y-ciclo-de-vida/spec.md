# Ventana inicial y ciclo de vida del servicio

Status: Approved — Gate 1 passed; amendments 1–6 approved
Version: 1.6.0
Last updated: 2026-08-06

## Overview

La aplicación ofrece al profesor una ventana similar a una carpeta desde la
cual administra el contenido compartido y controla si está disponible para los
estudiantes. La ventana principal solo aparece cuando el servicio interno está
listo para aceptar conexiones.

## Corrected assumptions

- Roles: un único profesor opera localmente; los estudiantes solo consumen el
  contenido publicado y no tienen acceso administrativo.
- Data ownership: la aplicación administra una carpeta compartida persistente
  perteneciente al profesor; arrastrar contenido lo copia y conserva el original.
- Error behavior: la ventana principal no se abre si el servicio interno no
  arranca; se muestra un mensaje independiente en español y la aplicación
  termina.
- Integration: el servicio de transferencia viene incluido, se ejecuta sin una
  consola visible y solo admite administración desde el computador servidor.
- Network profiles: una conexión local puede estar marcada por Windows como
  `Private` o `Public`; ambos perfiles son utilizables si la interfaz física
  tiene IPv4 RFC1918 y puerta de enlace. El perfil `Public` exige una advertencia
  local antes de mostrar la ventana.
- mDNS reachability: el responder nativo de Windows (Dnscache) tiene dos
  limitaciones medidas. (1) Solo contesta consultas A para el nombre real del
  equipo (`Environment.MachineName`); publicar un nombre personalizado
  devuelve éxito en la API pero no es resoluble. (2) Responde las *legacy
  unicast queries* que emiten las tablets Android —consultas desde un puerto
  efímero— siempre por multicast y nunca por unicast al puerto de origen,
  de modo que en redes que filtran multicast entre clientes la respuesta no
  llega al estudiante. Por eso la aplicación publica el servicio con el nombre
  del equipo (Enmienda 4) y además aloja su propio responder mDNS que contesta
  por unicast (Enmienda 5), lo que permite que el alias personalizable vuelva
  a ser una dirección publicada y visible.
- Scope: incluye la ventana tipo carpeta, operaciones locales básicas y control
  del ciclo de vida; excluye el diseño web definitivo y la distribución final.
- Visualization: mientras el servicio está compartiendo con una IP principal
  utilizable, la ventana muestra esa dirección también como código QR local; las
  direcciones basadas en alias y nombre de equipo permanecen solo en texto
  porque su disponibilidad depende de condiciones de red que un QR estático no
  puede reflejar.
- Performance: la aplicación completa debe quedar lista en menos de 5 segundos;
  el objetivo previo de mostrar la ventana en 2 segundos queda sustituido porque
  la ventana depende de verificar primero el servicio.

## User stories

### Primary

Como profesor, quiero abrir una carpeta que quede compartida automáticamente
para que mis estudiantes puedan descargar su contenido desde la red local.

### Secondary

Como profesor, quiero organizar el contenido compartido con operaciones
familiares para no tener que administrar un servidor técnico.

Como estudiante, quiero recibir una dirección utilizable para acceder al
material desde el navegador sin instalar una aplicación.

## Boundaries

### Always do

- Verificar que el servicio responde antes de mostrar la ventana principal o el
  estado “Compartiendo”.
- Mantener las operaciones administrativas dentro del computador servidor.
- Copiar el contenido arrastrado; nunca mover el original implícitamente.
- Mostrar estados y errores en español.
- Mantener una dirección IP utilizable cuando el alias local no se resuelva.
- Mostrar además una dirección automática y no editable basada en el nombre del
  equipo cuando Windows proporcione un nombre válido.
- Mostrar además un código QR local de la dirección IP principal mientras el
  servicio esté compartiendo; si la generación falla, la imagen se omite y se
  muestra un marcador visible en español. El QR nunca sustituye la dirección IP
  en texto.
- Admitir interfaces locales elegibles con perfil Windows `Private` o `Public`;
  advertir al profesor cuando comparta sobre un perfil `Public`.
- Conservar los archivos y preferencias entre aperturas.

### Ask first

- Añadir una dependencia, plugin o servicio nuevo.
- Cambiar el modelo de solo lectura para estudiantes.
- Alterar la ubicación de almacenamiento después de que contenga archivos.
- Ampliar el alcance al instalador, actualizaciones o interfaz web definitiva.

### Never do

- Mostrar la ventana principal si el servicio interno no está listo.
- Exponer controles administrativos a la red local.
- Mover, ejecutar o abrir automáticamente archivos arrastrados.
- Eliminar permanentemente contenido como alternativa silenciosa a la Papelera.
- Compartir rutas situadas fuera de la raíz autorizada.
- Reintentar indefinidamente el arranque o reinicio del servicio.

## Acceptance criteria

### AC-1: Inicio listo para compartir [MUST]

Dado un paquete íntegro, una carpeta compartida accesible y una red local
disponible,
cuando el profesor inicia la aplicación,
entonces la ventana principal aparece únicamente después de comprobar que el
servicio responde y muestra el estado “Compartiendo”.

### AC-2: Instancia única [MUST]

Dado que la aplicación ya está abierta,
cuando el profesor intenta iniciarla nuevamente bajo el mismo usuario,
entonces no se crea un segundo servicio y la ventana existente pasa al frente.

### AC-3: Carpeta persistente [MUST]

Dado que el profesor abre la aplicación por primera vez,
cuando no existe una configuración anterior,
entonces se crea una carpeta compartida dentro de
`Documentos\Open Folder\Compartidos`, se muestra su contenido y esa ubicación se
reutiliza en aperturas posteriores.

### AC-4: Copiar mediante arrastrar y soltar [MUST]

Dado un archivo o carpeta ubicado fuera de la raíz compartida,
cuando el profesor lo arrastra a una carpeta visible de la aplicación,
entonces se copia al destino seleccionado, el original permanece intacto y el
nuevo contenido aparece en la vista.

### AC-5: Progreso y cancelación de copia [MUST]

Dada una operación de copia que dura más de 500 milisegundos,
cuando está en curso,
entonces la aplicación muestra progreso y permite cancelarla; al cancelar no
queda un archivo parcial presentado como contenido compartible.

### AC-6: Organización local [MUST]

Dado que la ventana principal está abierta,
cuando el profesor crea una carpeta, renombra un elemento o solicita eliminarlo,
entonces la vista refleja la operación y toda eliminación requiere confirmación
antes de enviar el elemento a la Papelera de Windows.

### AC-7: Dirección visible y copiable [MUST]

Dado que el servicio está compartiendo con al menos una dirección utilizable,
cuando el profesor observa la barra superior,
entonces ve la dirección basada en el alias personalizable
(`http://<alias>.local:<port>/`) cuando el responder propio está activo, una
dirección mDNS basada en el nombre del equipo cuando la publicación haya sido
confirmada, una dirección automática no editable basada en el mismo nombre
(resoluble por DNS del router), la dirección IP de respaldo y una acción para
copiar cada dirección. Ninguna dirección por nombre sustituye la IP. Si hay
varias redes compatibles activas, la barra muestra una dirección IP principal
y permite desplegar todas las alternativas utilizables.

### AC-8: Alias editable y publicado [MUST]

Dado un alias válido guardado en las preferencias (p. ej. `clase`),
cuando la aplicación arranca o el profesor cambia el alias,
entonces el responder propio contesta consultas mDNS `A` para
`<alias>.local` sobre cada interfaz aprobada, la barra superior muestra la
dirección correspondiente y el cambio se persiste. Un alias inválido se
rechaza antes de aplicarse y conserva el valor anterior (AC-E2).

### AC-9: Colisión del puerto inicial [MUST]

Dado que el puerto 8080 está ocupado antes del inicio,
cuando la aplicación arranca,
entonces selecciona un puerto disponible, comprueba el servicio y muestra ese
puerto en todas las direcciones.

### AC-10: Control manual del servicio [MUST]

Dado que la ventana principal está abierta,
cuando el profesor detiene o vuelve a iniciar el servicio,
entonces el estado recorre “Detenido” o “Iniciando” y solo vuelve a
“Compartiendo” después de una comprobación satisfactoria.

### AC-11: Cierre controlado [MUST]

Dado que la aplicación inició el servicio,
cuando el profesor cierra la ventana principal,
entonces el servicio deja de aceptar conexiones en un máximo de 5 segundos y
solo se fuerza la terminación del proceso que pertenece a esa instancia.

### AC-12: Acceso remoto de solo lectura [MUST]

Dado un cliente conectado desde la red local,
cuando accede a cualquier dirección publicada,
entonces puede listar y descargar contenido, pero no puede crear, subir,
renombrar, eliminar ni administrar archivos.

### AC-13: Uso de red marcada como Pública [MUST]

Dada una interfaz física activa con IPv4 RFC1918, puerta de enlace y perfil
Windows `Public`,
cuando la aplicación está a punto de mostrar la ventana compartiendo,
entonces admite la interfaz y advierte al profesor que otros dispositivos de esa
LAN podrán descargar el material. La aplicación no modifica el firewall, el
router ni el perfil de Windows.

### AC-14: Material no sensible [MUST]

Dado el primer inicio de la aplicación,
cuando el profesor está a punto de comenzar a compartir,
entonces se le informa que el servicio usa HTTP y que no debe publicar notas,
credenciales, expedientes ni datos personales sensibles.

### AC-15: Conflictos de nombres [MUST]

Dado que ya existe un elemento con el mismo nombre en el destino,
cuando el profesor intenta copiar otro elemento,
entonces la aplicación ofrece “Reemplazar”, “Conservar ambos” y “Cancelar”, con
“Cancelar” como opción predeterminada. Si el conflicto ocurre al renombrar, no
se reemplaza el elemento existente y se solicita un nombre diferente.

### AC-16: Cierre durante una copia [MUST]

Dada una copia en curso,
cuando el profesor intenta cerrar la aplicación,
entonces se solicita confirmación para cancelar la copia y cerrar, con
“Mantener abierta” como opción predeterminada. Si confirma el cierre, se cancela
la operación, se limpia cualquier resultado parcial y después se detiene el
servicio.

### AC-17: Código QR de la dirección IP principal [MUST]

Dado que el servicio está compartiendo con una dirección IP principal
utilizable,
cuando el profesor observa la ventana principal,
entonces aparece un código QR local de esa dirección con la etiqueta "Escanea
con la cámara" centrada debajo. Si la dirección no es codificable o la
generación falla,
la imagen se omite y se muestra el marcador "QR no disponible" en su lugar. El
QR nunca sustituye la dirección en texto ni intenta representar direcciones
basadas en alias o nombre del equipo. La generación se realiza en local, sin
red ni telemetría, y no introduce dependencias nativas.

### AC-18: Responder mDNS propio [MUST]

Dado que el servicio está compartiendo sobre al menos una interfaz aprobada,
cuando un cliente de la red local consulta por `<alias>.local` o
`<computername>.local`,
entonces la aplicación responde con la IPv4 aprobada de la interfaz por la que
llegó la consulta. Una consulta *legacy unicast* (puerto de origen distinto de
5353) se responde por unicast a ese puerto de origen; una consulta normal se
responde por multicast. La aplicación solo responde por esos dos nombres,
únicamente sobre interfaces aprobadas, y nunca reenvía consultas, consulta
hacia afuera ni registra el contenido de las consultas.

### AC-19: Degradación del responder mDNS [MUST]

Dado que el socket mDNS no puede abrirse o no queda ninguna interfaz aprobada,
cuando la aplicación intenta activar el responder,
entonces el servicio sigue compartiendo por dirección IP, la dirección basada
en el alias no se presenta como disponible y la interfaz explica que el nombre
local no está disponible, sin exponer detalles internos ni fingir el estado.

### AC-E1: Fallo durante el inicio [MUST] 

Dado que el servicio falta, está corrupto, es incompatible, no puede usar la
carpeta o no responde en un máximo de 5 segundos,
cuando se inicia la aplicación,
entonces la ventana principal no aparece, se muestra un mensaje de error en
español y el proceso termina sin dejar un servicio ejecutándose.

### AC-E2: Caída inesperada del servicio [MUST]

Dado que la ventana principal está abierta y el servicio se detiene
inesperadamente,
cuando la aplicación detecta la caída,
entonces cambia a “Error”, deja de anunciar direcciones como disponibles y
ofrece un único intento manual de reinicio.

### AC-E3: Alias inválido [MUST]

Dado un alias vacío, de más de 63 caracteres o con caracteres no admitidos,
cuando el profesor intenta guardarlo,
entonces se conserva el alias anterior y se explica cómo corregir el valor.

### AC-E4: Eliminación no recuperable [MUST]

Dado que un elemento no puede enviarse a la Papelera,
cuando el profesor confirma su eliminación,
entonces la aplicación no lo borra permanentemente, conserva el contenido y
explica el error.

### AC-E5: Enlace fuera de la raíz [MUST]

Dado un enlace simbólico, junction o ruta que resuelve fuera de la carpeta
compartida,
cuando se intenta copiar, mostrar o servir,
entonces se rechaza el elemento y se informa al profesor sin revelar la ruta
interna a clientes remotos.

### AC-E6: Sin red local compatible [MUST]

Dado que el servicio interno responde pero no existe una interfaz física activa
con perfil Windows `Private` o `Public`, IPv4 RFC1918 y puerta de enlace,
cuando termina el arranque,
entonces la ventana principal se abre en estado “Sin red local compatible”, no anuncia
direcciones como disponibles y cambia automáticamente a “Compartiendo” después
de detectar y comprobar una interfaz compatible.

### AC-E7: Copia recursiva [MUST]

Dada una carpeta compartida o uno de sus directorios,
cuando el profesor intenta copiarla dentro de sí misma o de uno de sus
descendientes,
entonces la operación se rechaza antes de crear contenido y se explica el motivo.

### AC-E8: Fallo de almacenamiento durante una copia [MUST]

Dada una copia en curso,
cuando se agota el espacio o se pierden los permisos de escritura,
entonces la operación termina con un mensaje en español, el original permanece
intacto y ningún resultado parcial se presenta como contenido compartible.

### AC-E9: Preferencias corruptas [MUST]

Dado que las preferencias guardadas no pueden validarse,
cuando se inicia la aplicación,
entonces se conservan para diagnóstico local, se restablecen el alias `clase`,
el puerto 8080 y la carpeta compartida predeterminada, y se informa al profesor
sin exponer detalles a clientes remotos.

### AC-E10: Servicio huérfano [MUST]

Dado un cierre anormal anterior,
cuando la aplicación encuentra un proceso de servicio que puede verificar como
perteneciente a Open Folder,
entonces lo detiene antes de iniciar uno nuevo. Si no puede verificar su
pertenencia, no lo termina y muestra un error de inicio.

### AC-E11: Nombre del equipo no utilizable [MUST]

Dado que Windows no proporciona un nombre de equipo válido para una URI HTTP,
cuando se construye el conjunto de direcciones,
entonces se omite únicamente la dirección basada en el equipo, se conservan la
IP y el alias disponible, y el servicio continúa compartiendo sin inventar ni
persistir otro nombre.

### AC-NF1: Tiempo de inicio [MUST]

Dado un computador con Windows 10/11 de 64 bits, procesador de cuatro núcleos,
8 GB de RAM y almacenamiento SSD,
cuando se inicia la aplicación con hasta 1.000 elementos en la carpeta raíz,
entonces la ventana principal queda visible y lista para compartir en menos de
5 segundos en al menos 95 de 100 ejecuciones.

### AC-NF2: Respuesta de la interfaz [MUST]

Dada la ventana con hasta 1.000 elementos en una carpeta,
cuando el profesor navega, selecciona un elemento o abre un menú,
entonces la respuesta visual comienza en menos de 200 milisegundos en al menos
95 de 100 interacciones, sin contar operaciones de disco.

### AC-NF3: Descargas concurrentes iniciales [SHOULD]

Dado el computador de referencia conectado por Ethernet a una LAN de 1 Gbps y
30 clientes concurrentes,
cuando cada cliente descarga un archivo de 10 MB,
entonces todas las descargas terminan sin errores del servidor ni cierre de la
aplicación.

### AC-X1: Interfaz web definitiva [WONT]

Esta feature no incluye el diseño web definitivo para estudiantes. Se utilizará
la experiencia disponible del servicio interno hasta que una feature posterior
especifique la interfaz táctil.

### AC-X2: Distribución final [WONT]

Esta feature no crea el instalador final, actualizaciones automáticas ni firma
de código; esas capacidades se especificarán por separado.

### AC-X3: Capacidades remotas adicionales [WONT]

Esta feature no incluye HTTPS, cuentas, PIN, subidas, modificaciones remotas,
historial de descargas ni límites avanzados de ancho de banda. La inclusión de
un código QR local de la dirección IP principal se cubre por AC-17.

### AC-X4: Editor de alias y dirección basada en alias [SUPERSEDED]

La Enmienda 4 retiró el editor de alias y la dirección
`<alias>.local:<port>/` porque el responder nativo de Windows no podía
resolverlos. La Enmienda 5 revierte esa retirada: con el responder propio la
dirección vuelve a ser resoluble, por lo que el editor y la dirección
regresan al alcance (AC-8 y AC-18). Este criterio se conserva como registro
histórico y ya no es `[WONT]`.

## Out of scope

- Interfaz web definitiva y personalización visual para tablets.
- Instalador final, actualización automática y firma de releases.
- Cuentas, autenticación o permisos por estudiante.
- Cualquier escritura iniciada desde un cliente remoto.
- HTTPS o distribución de certificados.
- Analítica o historial de actividad.
- Soporte para sistemas operativos distintos de Windows.
- Actualización o instalación de plugins del servicio interno.

## Open questions

- [RESOLVED] Si al copiar o renombrar ya existe un elemento con el mismo nombre,
  ¿qué comportamiento se utiliza? → Decisión: al copiar se ofrecen reemplazar,
  conservar ambos o cancelar, con cancelar como opción predeterminada; al
  renombrar se exige un nombre diferente.
- [RESOLVED] Si el profesor intenta cerrar la aplicación durante una copia,
  ¿debe pedirse confirmación? → Decisión: se pregunta si desea cancelar y cerrar,
  con mantener abierta como opción predeterminada.
- [RESOLVED] Si existen varias redes privadas activas, ¿se muestra una dirección
  IP principal o todas? → Decisión: se muestra una principal y una sección
  desplegable con todas las alternativas utilizables.
- [RESOLVED] ¿Qué ocurre si el servicio arranca pero no existe una red local
  compatible? → Decisión: la ventana abre en estado informativo sin anunciar
  direcciones y se recupera automáticamente cuando aparece una interfaz
  `Private` o `Public` que cumple los controles LAN-only.

## Gate 1

- [x] Todos los criterios `[MUST]` son verificables independientemente.
- [x] No contiene elecciones de framework, clases o funciones.
- [x] No quedan aclaraciones pendientes.
- [x] Incluye errores, seguridad y casos límite.
- [x] El alcance excluido es explícito.
- [x] Todo criterio tiene prioridad MoSCoW.
- [x] Los requisitos no funcionales tienen umbrales medibles.
- [x] Aprobado por el responsable del proyecto el 2026-08-03.

## Change history

### 1.6.0 — 2026-08-06

- Enmienda 6 aprobada por el responsable del proyecto.
- AC-17 cambia la etiqueta bajo el código QR de "Código QR" a "Escanea con la
  cámara": el texto anterior describía lo que ya se ve en pantalla en lugar de
  indicar qué hacer con ello. El marcador "QR no disponible" no cambia.
- AC-E3 se matiza en su implementación, sin cambiar el criterio: las letras
  mayúsculas dejan de tratarse como alias inválido y se convierten a
  minúsculas al escribirlas, porque las etiquetas de host mDNS no distinguen
  mayúsculas y "Clase" y "clase" nombran la misma dirección. Solo los
  caracteres realmente no admitidos producen aviso, ahora visible junto al
  campo del alias en lugar de en la barra inferior.
- El panel de direcciones se reorganiza (jerarquía alias > IP de respaldo, QR
  centrado verticalmente) y la ventana principal abre en 900×640 en vez de
  1080×700, con un mínimo de 780×520 en vez de 820×520. Sin cambios de
  contrato, de red ni de permisos.
- Corrección de registro: el encabezado declaraba `1.4.0` mientras el historial
  ya contenía `1.5.0`. Queda alineado en `1.6.0`.

### 1.5.0 — 2026-08-05

- Enmienda 5 aprobada por el responsable del proyecto.
- Causa raíz medida que completa el diagnóstico de la Enmienda 4: Windows
  responde las *legacy unicast queries* (las que emiten las tablets Android)
  siempre por multicast y nunca por unicast al puerto de origen. En redes que
  filtran multicast entre clientes la respuesta nunca llega al estudiante, lo
  que explica que la IP funcionara y ninguna dirección por nombre lo hiciera.
  Verificado en positivo: con responder propio, una tablet real abrió
  `http://aula.local:8080/` en 11 ms sobre el mismo hotspot.
- La aplicación aloja un responder mDNS propio (AC-18) que contesta `A` para
  `<alias>.local` y `<computername>.local`, con degradación explícita a IP
  cuando no puede activarse (AC-19).
- El alias personalizable vuelve a publicarse, editarse y mostrarse: AC-7 y
  AC-8 se reformulan y AC-X4 pasa de `[WONT]` a `[SUPERSEDED]`.
- El contrato `contracts/network-addressing.md` se reabre a v1.4.0: nueva
  sección `RespondToNameQueries` y regreso de la línea `alias:` a
  `AddressSet`. La publicación DNS-SD de la Enmienda 4 se conserva intacta.
- Sin dependencias nuevas (`System.Net.Sockets` de la BCL). Sin cambios en
  DNS, firewall, router, perfiles de red ni en el modelo remoto de solo
  lectura. No se emplean plugins de HFS.

### 1.4.0 — 2026-08-05

- Enmienda 4 aprobada por el responsable del proyecto.
- El servicio pasa a publicarse por DNS-SD/mDNS usando el nombre real del
  equipo (`Environment.MachineName`) como host, y como instancia
  `Open Folder-<computername>`. La causa raíz verificada es que el responder
  nativo de Windows (Dnscache) solo contesta consultas A para nombres reales
  del equipo, no para nombres personalizados.
- La dirección `<alias>.local:<port>/` deja de aparecer en la UI y de
  publicarse vía mDNS. El campo `alias` se conserva en `settings.json` por
  compatibilidad. AC-7 se reformula; AC-8 pasa a ser un requisito de
  compatibilidad (preservar el valor leído sin usarlo); AC-X4 declara
  explícitamente la retirada del editor y de la dirección basada en alias.
- El contrato `contracts/network-addressing.md` (LOCKED) se reabre: §
  `PublishAlias` cambia `hostname: <alias>.local` por `hostname:
  <computername>.local`; § `AddressSet` elimina la línea `alias:` y
  conserva `computer:` más la nueva `mdns:`. Sin cambios en perfiles,
  firewall ni router.

### 1.3.0 — 2026-08-05

- Enmienda 3 aprobada por el responsable del proyecto.
- AC-17 incorpora la visualización local de un código QR de la dirección IP
  principal mientras el servicio está compartiendo, con etiqueta "Código QR"
  centrada y marcador visible "QR no disponible" ante fallos de generación.
- La generación es local, sin red ni telemetría, y solo representa la IP
  principal: las direcciones por alias y nombre de equipo permanecen en texto.
- El QR deja de figurar como `WONT` en AC-X3 y se retira de `Out of scope`.
- Nota de trazabilidad: el código QR existía como implementación adelantada
  antes de esta enmienda. La presente versión formaliza su alcance y límites.

### 1.2.0 — 2026-08-04

- Enmienda 2 aprobada por el responsable del proyecto.
- AC-7 incorpora una dirección automática y no editable basada en el nombre de
  Windows, sin desplazar la IP obligatoria ni el alias opcional.
- AC-E11 define la degradación segura cuando el nombre no puede formar una URI.

### 1.1.0 — 2026-08-04

- Enmienda 1 aprobada por el responsable del proyecto.
- Los perfiles Windows `Public` y `Private` son elegibles bajo los mismos
  controles LAN-only; `Public` requiere advertencia local.
- AC-13 y AC-E6 sustituyen la suposición errónea de que solo un perfil
  `Private` representa una LAN válida.

### 1.0.0 — 2026-08-03

- Gate 1 aprobado por el responsable del proyecto.
- Los requisitos quedan estables para producir el plan técnico y los contratos.

### 0.2.0 — 2026-08-03

- Se añadió el requisito de no mostrar la ventana principal si HFS no arranca.
- Se resolvieron conflictos de nombres, cierre durante copia, múltiples redes,
  ausencia de red, preferencias corruptas y servicio huérfano.
