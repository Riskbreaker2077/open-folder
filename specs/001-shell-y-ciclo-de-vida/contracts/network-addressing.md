# Contrato de red y direcciones

Status: LOCKED — Gate 2 passed; amendments 1–5 approved
Version: 1.4.0

## SelectInterfaces

Input: snapshot de adaptadores y perfiles de red de Windows.

Output: lista ordenada de interfaces aprobadas.

Una interfaz es aprobada únicamente si está activa, tiene perfil `Private` o
`Public`, IPv4 RFC1918, puerta de enlace y no es loopback, túnel, virtual ni
APIPA. `DomainAuthenticated` y `Unknown` quedan fuera de esta enmienda.
Orden: métrica ascendente, índice ascendente, IPv4 ascendente.

El resultado indica además si existe al menos una interfaz seleccionada con
perfil `Public`, para que el bootstrap muestre una advertencia local antes de
abrir la ventana. La selección no modifica el perfil, el firewall ni el router.

## SelectPort

Input: puerto preferido y todas las IPv4 aprobadas.

Output: el puerto preferido si puede reservarse en cada IPv4; en caso contrario,
el primer puerto común disponible entre 8081 y 65535. La búsqueda tiene límite
de tiempo y solo el arranque real de HFS confirma la selección.

## PublishHostName

Input: nombre del equipo (validado como una única etiqueta DNS) y lista
aprobada.

Por interfaz se registra:

- servicio: `Open Folder-<computername>._http._tcp.local` (instancia
  única por computador para reducir huérfanos observados durante la
  depuración);
- hostname: `<computername>.local`;
- dirección: IPv4 de la interfaz;
- puerto: puerto externo;
- índice: índice de interfaz.

Output:

- `Published` si todos los registros se confirman;
- `PartiallyAvailable` si falla una interfaz;
- `Unavailable` si no se publica ninguna.

`PartiallyAvailable` y `Unavailable` mantienen las direcciones IP utilizables y
nunca presentan la dirección mDNS como disponible.

Notas:

- El campo `hostName` de `DnsServiceConstructInstance` debe ser el nombre
  real del equipo validado como etiqueta DNS. El responder nativo de Windows
  (Dnscache) solo contesta consultas `A` para nombres reales del equipo;
  publicar un nombre inventado devuelve éxito de la API pero no es
  resoluble.
- Desde la Enmienda 5 esta publicación DNS-SD convive con
  `RespondToNameQueries`; ninguna sustituye a la otra.

## RespondToNameQueries

Input: alias válido, nombre del equipo, puerto externo y lista aprobada.

La aplicación aloja su propio responder mDNS porque el responder nativo de
Windows responde las *legacy unicast queries* únicamente por multicast, y las
redes que aíslan clientes (hotspot, *client isolation*) descartan esa
respuesta antes de que llegue al estudiante.

Comportamiento por consulta recibida:

| Condición | Respuesta |
|---|---|
| `QNAME` = `<alias>.local` o `<computername>.local`, `QTYPE` `A` (1) o `ANY` (255) | registro `A` con la IPv4 aprobada de la interfaz por la que llegó |
| Puerto de origen distinto de 5353 (*legacy unicast*) | unicast a ese puerto, repitiendo la sección Question, TTL 10 s, clase `IN` sin *cache-flush* |
| Puerto de origen 5353 (consulta normal) | multicast a 224.0.0.251:5353, TTL 120 s, clase `IN` con *cache-flush* |
| Cualquier otro nombre, tipo o una respuesta entrante | se ignora sin emitir nada |

Restricciones:

- Escucha únicamente en interfaces aprobadas y responde solo con las IPv4
  aprobadas; nunca anuncia una interfaz no aprobada.
- Nunca reenvía consultas, no consulta hacia afuera, no registra el contenido
  de las consultas ni las direcciones de los clientes.
- Convive con el responder nativo en el puerto 5353 mediante `SO_REUSEADDR`
  más membresía al grupo 224.0.0.251.
- Un cambio de alias, de red o del conjunto aprobado reinicia el responder con
  los nombres y direcciones nuevos.

Output:

- `Active` cuando responde en todas las interfaces aprobadas;
- `PartiallyActive` cuando alguna interfaz no pudo activarse;
- `Unavailable` cuando ninguna pudo activarse (por ejemplo, si otro proceso
  acapara el socket 5353).

`PartiallyActive` y `Unavailable` mantienen utilizables las direcciones IP y
nunca presentan la dirección basada en alias como disponible.

## BuildComputerNameAddress

Input: nombre estándar del equipo Windows y puerto externo elegido.

El nombre se normaliza a minúsculas y solo es utilizable si forma una única
etiqueta DNS de 1–63 caracteres ASCII: letras, números y guiones, sin guion
inicial ni final.

Output:

- `http://<computer-name>:<port>/` cuando el nombre es válido;
- `null` cuando falta o no es válido.

La dirección es automática, no editable y no se persiste. Se presenta como una
alternativa dependiente de la resolución de nombres de la LAN; nunca sustituye
ni oculta una dirección IP. Construirla no modifica DNS, firewall ni router.

## AddressSet

```text
alias:    http://<alias>.local:<port>/  (opcional, servida por el responder
          propio)
mdns:     http://<computer-name>.local:<port>/  (opcional, mDNS-routed)
computer: http://<computer-name>:<port>/ (opcional, no editable, depende
          del DNS del router)
primary:  http://<primary-ip>:<port>/
others:   http://<other-ip>:<port>/
```

Las URI siempre incluyen el puerto elegido. No contienen rutas locales. La
línea `alias:` regresa con la Enmienda 5 y solo se presenta cuando
`RespondToNameQueries` está `Active`.

## Cambio de red

El cambio invalida el `AddressSet`, despublica mDNS y reconcilia el grupo:
detiene miembros retirados e inicia miembros nuevos. Solo vuelve a
`Sharing` después de comprobar el grupo completo. Sin interfaz compatible, el
estado interno legado es `NoPrivateNetwork`; la UI lo presenta como “Sin red
local compatible”.
