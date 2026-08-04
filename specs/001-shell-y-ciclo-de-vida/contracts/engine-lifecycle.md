# Contrato del motor y su ciclo de vida

Status: LOCKED — Gate 2 passed; amendment 1 approved
Version: 1.1.0

## Start

Input:

- raíz compartida validada;
- alias validado;
- puerto preferido;
- conjunto de interfaces locales aprobadas con perfil `Private` o `Public`;
- manifest de HFS verificado.

Output:

- `Started(snapshot, lease)` si cada miembro responde dentro del presupuesto;
- `NoPrivateNetwork(snapshot)` si HFS puede validarse localmente pero no hay una
  interfaz compatible. El nombre se conserva como token interno legado;
- `Failed(code)` en cualquier otro caso.

Invariantes:

- máximo dos intentos de grupo: puerto preferido y un fallback;
- presupuesto total de 5 segundos;
- procesos sin consola y sin privilegios elevados;
- la ventana principal no se crea ante `Failed`;
- ningún miembro se anuncia antes de que todo el grupo esté listo.

## Stop

Input: `EngineLease` de la instancia activa.

Output: `Stopped` cuando todos los sockets dejan de aceptar conexiones y se
elimina el lease.

Se solicita cierre limpio, se espera hasta 5 segundos y solo entonces se fuerza
un proceso cuya identidad completa coincide con el lease. Nunca se termina por
nombre de ejecutable.

## RecoverOrphan

Input: lease previo y tabla de procesos local.

Output:

- `NoOrphan`;
- `Recovered` si cada proceso vivo se verificó y detuvo;
- `OwnershipUnverified` si existe al menos una coincidencia incompleta.

`OwnershipUnverified` bloquea el arranque y no termina procesos.

## Health

Una instancia está lista si un GET a `/` por su dirección exacta y puerto
devuelve una respuesta HTTP válida de la versión soportada. No se usa la API
administrativa.

## Fallos seguros

- `Engine.Missing`
- `Engine.ChecksumMismatch`
- `Engine.Incompatible`
- `Engine.ConfigRejected`
- `Engine.PortUnavailable`
- `Engine.StartTimeout`
- `Engine.Exited`
- `Engine.FolderUnavailable`
- `Engine.OwnershipUnverified`

Los detalles técnicos se conservan solo en diagnóstico local sin rutas ni
nombres de archivos compartidos.
