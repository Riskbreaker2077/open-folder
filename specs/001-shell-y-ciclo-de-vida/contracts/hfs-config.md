# Contrato de configuración HFS 3

Status: LOCKED — Gate 2 passed; amendment 1 approved
Version: 1.1.0
Pinned engine: HFS 3.2.2

Cada miembro recibe un directorio de trabajo aislado y un `config.yaml`
generado. El documento puede serializarse como JSON compatible con YAML para
evitar concatenar o escapar texto manualmente.

Cuando no existe una red local compatible se permite una única instancia diagnóstica enlazada
a `127.0.0.1`. Sirve para comprobar la integridad del motor, nunca se anuncia y
se sustituye por el grupo privado cuando aparece una red aprobada.

## Semántica obligatoria

| Propiedad | Valor |
|---|---|
| `port` | puerto externo elegido |
| `listen_interface` | IPv4 exacta de una interfaz aprobada (`Private` o `Public`); `127.0.0.1` solo en modo diagnóstico |
| `open_browser_at_start` | `false` |
| `localhost_admin` | `false` |
| `enable_plugins` | lista vacía |
| `track_ips` | `false` |
| `vfs.source` | raíz compartida canónica |
| `vfs.can_read` | `true` |
| `vfs.can_list` | `true` |
| `vfs.can_upload` | `false` |
| `vfs.can_delete` | `false` |
| `vfs.can_archive` | `false` |

No se configuran cuentas, contraseñas, HTTPS, actualización, DNS dinámico ni
administración remota. El entorno del proceso establece `DISABLE_UPDATE=true`.

## Precondiciones

- El ejecutable coincide con versión y SHA-256 del manifest.
- La raíz existe, es una carpeta local y no es reparse point.
- La dirección pertenece a la interfaz indicada y cumple la política local
  aprobada.
- El puerto está entre 1024 y 65535.

## Validación

La prueba contractual inicia el binario fijado con el fixture generado y
demuestra:

1. escucha solo en la IPv4 esperada;
2. lista y descarga un archivo de prueba;
3. rechaza upload, delete y API administrativa desde loopback y LAN;
4. no carga plugins ni abre navegador;
5. al cambiar la raíz del fixture no puede acceder a la raíz anterior.

Si una propiedad cambia de nombre o semántica en una actualización de HFS, el
build falla hasta aprobar un nuevo contrato.
