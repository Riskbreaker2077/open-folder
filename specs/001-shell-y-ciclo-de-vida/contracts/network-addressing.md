# Contrato de red, alias y direcciones

Status: LOCKED — Gate 2 passed; amendments 1–2 approved
Version: 1.2.0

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

## PublishAlias

Input: alias válido, puerto y lista aprobada.

Por interfaz se registra:

- servicio: `Open Folder._http._tcp.local`;
- hostname: `<alias>.local`;
- dirección: IPv4 de la interfaz;
- puerto: puerto externo;
- índice: índice de interfaz.

Output:

- `Published` si todos los registros se confirman;
- `PartiallyAvailable` si falla una interfaz;
- `Unavailable` si no se publica ninguna.

`PartiallyAvailable` y `Unavailable` mantienen las direcciones IP utilizables y
nunca presentan el alias fallido como disponible.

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
alias:    http://<alias>.local:<port>/  (opcional)
computer: http://<computer-name>:<port>/ (opcional, no editable)
primary:  http://<primary-ip>:<port>/
others:   http://<other-ip>:<port>/
```

Las URI siempre incluyen el puerto elegido. No contienen rutas locales.

## Cambio de red

El cambio invalida el `AddressSet`, despublica mDNS y reconcilia el grupo:
detiene miembros retirados e inicia miembros nuevos. Solo vuelve a
`Sharing` después de comprobar el grupo completo. Sin interfaz compatible, el
estado interno legado es `NoPrivateNetwork`; la UI lo presenta como “Sin red
local compatible”.
