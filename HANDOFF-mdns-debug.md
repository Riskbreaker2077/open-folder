# Handoff — depuración de mDNS en Open Folder (2026-08-04/05)

Contexto para una nueva sesión de Claude Code. Objetivo: determinar por qué las
direcciones por nombre (`http://<alias>.local:8080/` y `http://<hostname>:8080/`)
no funcionan desde tablets/celulares, cuando la dirección IP siempre funciona.

## Qué es Open Folder (mínimo necesario)

- App WPF (repo `C:\Users\Camil\Desktop\Desarrollo\open-folder`) que comparte
  una carpeta en LAN usando HFS 3.2.2 como proceso hijo.
- Publica mDNS con la API nativa de Windows (`dnsapi.dll`,
  `DnsServiceRegister`) vía `WindowsMdnsPublisher`/`DnsServiceInterop`
  (`src/OpenFolder.App/Windows/Networking/`). Un registro por interfaz
  aprobada: servicio `Open Folder._http._tcp.local`, hostname `<alias>.local`.
- La UI muestra tres direcciones: alias (`.local`, opcional), nombre del equipo
  (opcional), IP (siempre; es la garantizada por diseño). El contrato
  (`specs/001-shell-y-ciclo-de-vida/contracts/network-addressing.md`, LOCKED)
  define alias y hostname como "mejor esfuerzo", nunca sustitutos de la IP.
- Settings en `%LOCALAPPDATA%\OpenFolder\settings.json` (alias actual: `canu`).

## Estado de las pruebas de aceptación (contexto)

- Recorrido humano AC-1..AC-16 y AC-E3 completo y documentado en
  `specs/001-shell-y-ciclo-de-vida/acceptance-results.md` (v0.5.0).
- Un bug real (AC-15, diálogo de conflicto de copia) encontrado y corregido
  (commits `d3c2d42` test, `57db931` fix, `16b23e5` docs, en `main` local,
  SIN push).
- Auditoría de trazabilidad en `traceability.md`; solo falta aprobación del
  responsable en Gate 5.

## Síntoma original

Desde un celular Android (Chrome), en la red del hotspot del celular
("Estofadito 4", perfil Windows **Público**):

- `http://10.186.222.44:8080/` → funciona.
- `http://camilo:8080/` (hostname) → `DNS_PROBE_FINISHED_NXDOMAIN` (esperado:
  Android no resuelve nombres NetBIOS/LAN; necesitaría DNS local del router).
- `http://canu.local:8080/` (alias mDNS) → también falla (este es el que
  debería poder funcionar y es el objeto de esta depuración).
- Una app de exploración mDNS en el teléfono ("Service Browser"/similar) NO ve
  el servicio anunciado.

## Hallazgos de la depuración en el PC del profesor (lo importante)

1. `ping -4 canu.local` falla **en el propio PC** que publica. Es decir, el
   problema NO empieza en la tablet: el responder local no contesta.
2. Una consulta mDNS cruda (UDP a `224.0.0.251:5353`, registro A de
   `canu.local` — script abajo) tampoco recibe respuesta.
3. Causa raíz encontrada: **apps Chromium/Electron acaparan el socket UDP
   5353** y dejan sin él al responder mDNS de Windows (servicio Dnscache,
   proceso `svchost`):
   - Primero `msedge` tenía `0.0.0.0:5353` (IPv4) y svchost solo `:::5353`.
   - Cerrado Edge, la app de escritorio de **ChatGPT** tenía AMBOS sockets.
   - Cerrada ChatGPT, svchost recuperó ambos (`0.0.0.0:5353` y `:::5353`).
4. Descartado: firewall (reglas mDNS entrantes activas incluso en perfil
   Público) y membresía multicast (la interfaz Wi-Fi está unida a
   `224.0.0.251`).
5. **Punto donde quedó la sesión**: incluso con svchost dueño de ambos
   sockets, la consulta cruda seguía sin respuesta — la hipótesis es que el
   registro quedó huérfano/perdido mientras los sockets estaban robados, y
   faltó re-publicar (botón **Detener servicio** → iniciar en Open Folder) y
   repetir la consulta. **Ese re-test es lo primero que hay que hacer.**
6. Confound adicional no resuelto: toda la prueba fue sobre el hotspot del
   celular, y los hotspots suelen filtrar multicast entre clientes (AP
   isolation) aunque permitan unicast (por eso la IP funciona). Un resultado
   negativo en esa red NO condena ni al PC ni a la tablet. Hace falta probar
   sobre un router real.

## Conclusión provisional

No es la tablet ni el código de la app: es (a) el entorno del PC — apps
Chromium robando el socket 5353 — y posiblemente (b) la red hotspot filtrando
multicast. `DnsServiceRegister` devuelve éxito aunque el responder no pueda
contestar después: la app cree que publicó y muestra el alias (falso positivo
ambiental, no bug del código).

## Cómo avanzar en el computador nuevo (árbol de decisión)

Ejecutar en orden; cada paso aísla un eslabón (PC → red → tablet):

1. **Antes de abrir Open Folder**, revisar quién tiene el puerto 5353:

   ```powershell
   Get-NetUDPEndpoint -LocalPort 5353 | ForEach-Object {
       $p = Get-Process -Id $_.OwningProcess -ErrorAction SilentlyContinue
       "{0}:{1} -> PID {2} ({3})" -f $_.LocalAddress, $_.LocalPort, $_.OwningProcess, $p.ProcessName
   }
   ```

   Debe aparecer `svchost` en `0.0.0.0:5353` **y** `:::5353`. Si aparece
   Edge/Chrome/ChatGPT/Spotify/Discord/Teams u otra app, cerrarla del todo
   (incluidos procesos en segundo plano) hasta que svchost tenga ambos.

2. Abrir Open Folder, confirmar estado **Compartiendo** y que la "Dirección
   para estudiantes" muestra `http://<alias>.local:<puerto>/`.

3. **Prueba local en el mismo PC**: `ping -4 <alias>.local`.
   - Resuelve → el responder del PC está sano; pasar al paso 4.
   - No resuelve → repetir paso 1 (¿alguien retomó el socket?); probar
     Detener/Iniciar servicio en la app para re-publicar; repetir ping.

4. **Consulta multicast cruda desde el mismo PC** (prueba definitiva del lado
   publicador; ajustar `$alias` y el nombre de interfaz si no es "Wi-Fi"):

   ```powershell
   $alias = "canu"
   $wifiIp = (Get-NetIPAddress -AddressFamily IPv4 -InterfaceAlias "Wi-Fi").IPAddress
   $local = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Parse($wifiIp), 0)
   $udp = New-Object System.Net.Sockets.UdpClient($local)
   $udp.Client.ReceiveTimeout = 3000
   $packet = New-Object System.Collections.Generic.List[byte]
   $packet.AddRange([byte[]](0,0, 0,0, 0,1, 0,0, 0,0, 0,0))
   foreach ($label in @($alias, "local")) {
       $packet.Add([byte]$label.Length)
       $packet.AddRange([System.Text.Encoding]::ASCII.GetBytes($label))
   }
   $packet.AddRange([byte[]](0, 0,1, 0,1))
   $dest = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Parse("224.0.0.251"), 5353)
   [void]$udp.Send($packet.ToArray(), $packet.Count, $dest)
   $remote = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Any, 0)
   try {
       $r = $udp.Receive([ref]$remote)
       Write-Host "RESPUESTA de $($remote.Address) ($($r.Length) bytes)"
   } catch { Write-Host "SIN RESPUESTA" }
   $udp.Close()
   ```

5. **Desde la tablet/celular en la misma red**: app de exploración mDNS
   ("Service Browser" o "Bonjour Browser" en Play Store). ¿Aparece
   `Open Folder` / `_http._tcp` / `<alias>.local`?

6. **Repetir 3–5 sobre un router real** (casa/colegio), no sobre hotspot.

### Interpretación

| Evidencia | Diagnóstico |
|---|---|
| Paso 3/4 fallan en el PC | Problema en el PC: responder sin socket (paso 1) o registro huérfano (re-publicar con Detener/Iniciar) |
| Pasos 3/4 OK, pero la app de la tablet no ve nada | La red filtra multicast (típico de hotspot / AP isolation del router) |
| La app de la tablet SÍ ve el servicio, pero Chrome no abre `<alias>.local` | Limitación del cliente Android: versiones viejas no resuelven `.local` en el navegador y no hay app que lo arregle; Android 13+ debería poder |
| Todo funciona en router real | El culpable era el hotspot; documentar y cerrar |

### Notas finales

- La IP siempre es el respaldo garantizado por diseño; nada de esto bloquea el
  uso normal de la app.
- El hostname (`http://<hostname>:8080/`) es un caso distinto al alias: depende
  del DNS del router (registro DHCP→DNS), no de mDNS. En Android casi nunca
  funciona sin router con DNS local. No confundir los dos síntomas.
- Si se confirma el patrón "socket robado por Chromium", vale la pena discutir
  (como enmienda futura, no como fix inmediato) si la app debería verificar la
  resolución real tras publicar, en vez de confiar solo en el éxito de
  `DnsServiceRegister`, y degradar el alias a `Unavailable` con un mensaje
  útil. El contrato actual (LOCKED) no exige esa verificación.

---

> **NOTA (misma mañana, más tarde):** la conclusión de esta sección
> ("responder corrupto") resultó **equivocada** — la produjo un bug en el
> decodificador de flags DNS del listener de diagnóstico, que marcaba los
> anuncios como consultas. La causa raíz real está en la sección siguiente
> ("Causa raíz definitiva"). Se conserva esta sección como registro del camino.

## Sesión 2026-08-05 (mañana): causa raíz confirmada en el PC

Diagnóstico ejecutado en el PC `CAMILO` (Wi-Fi 10.28.102.44, hotspot
"Estofadito 4", perfil Público). Resultados en orden:

1. **Edge tenía robados ambos sockets 5353** (0.0.0.0 y ::). Se cerró Edge y
   `svchost` (Dnscache) recuperó ambos. Confirmado el patrón del handoff.
2. Con socket sano y Open Folder recién arrancado, `ping -4 canu.local` y la
   consulta multicast cruda siguieron fallando. La regla de firewall
   "mDNS (UDP entrante)" está habilitada incluso en perfil Pública: firewall
   descartado también en este PC.
3. **Captura con listener propio en 5353** (ReuseAddress junto a svchost):
   - El multicast del hotspot SÍ fluye entre clientes (se recibieron paquetes
     mDNS de otro dispositivo de la red, 10.28.102.202).
   - Al arrancar Open Folder se ven las sondas (probes) de
     `Open Folder._http._tcp.local` y `canu.local` emitidas por svchost:5353.
   - **Nunca aparece ni un solo anuncio/respuesta mDNS en 45 s.** El registro
     jamás pasa de la fase de sondeo.
   - Un probe de 554 bytes revela **registros zombi acumulados dentro de
     Dnscache**: `Open Folder(1)`, `(2)`, `(3)` y hosts `clase-<hex>.local`
     de ejecuciones anteriores (la app se mató con taskkill/Stop-Process en
     las pruebas y nunca des-registró).
4. Cerrar Open Folder con gracia y relanzar NO limpia los zombis (viven en el
   servicio, no en el proceso de la app).
5. **Prueba concluyente**: registro de un nombre virgen
   (`PruebaClaude9019._http._tcp.local` / `prueba9019.local`) con una
   implementación mínima de referencia de `DnsServiceRegister` (Add-Type,
   P/Invoke idéntico al de la app). El callback devolvió **status 0 (éxito)**
   y aun así ni la consulta multicast ni `ping prueba9019.local` resuelven.

**Conclusión**: el responder mDNS de Dnscache en este PC está corrupto:
acepta registros (y reporta éxito — falso positivo confirmado), sonda, pero
nunca anuncia ni contesta, y arrastra zombis. NO es el código de la app.
Probablemente quedó así por el episodio del socket robado por Edge/ChatGPT.

**Remedio pendiente**: reiniciar el servicio Dnscache (su svchost —
verificado: aloja SOLO Dnscache — se puede matar elevado y Windows lo
relanza) o reiniciar el PC. La sesión de Claude no pudo elevar (UAC bloqueado
por permisos del entorno). Tras el reinicio, verificar en este orden:

1. Que nadie robe 5353 (cerrar Edge/ChatGPT; ojo con el "inicio rápido" /
   startup boost de Edge, que lo arranca en segundo plano al iniciar sesión).
2. Repetir el test del nombre virgen ANTES de abrir Open Folder: si un nombre
   nuevo responde, el responder quedó sano.
3. Abrir Open Folder y probar `ping -4 canu.local` y desde la tablet.
4. Si todo funciona en el hotspot, repetir igualmente sobre router real.

**Sobre la "dirección del equipo"** (`http://camilo:8080/`): no depende de
mDNS sino del DNS del router (registro DHCP→DNS). En hotspot de celular nunca
va a funcionar; en un router real depende del router. No hay nada que arreglar
en la app para ese caso: es mejor esfuerzo por contrato.

---

## Sesión 2026-08-05 (continuación): CAUSA RAÍZ DEFINITIVA

Tras reiniciar Dnscache (limpió los zombis, no cambió el síntoma) y corregir
el decodificador del listener (los flags DNS se leían mal y TODOS los
paquetes salían como "consulta"), la captura decodificada mostró que el
responder de Windows **sí funciona**: sonda, **anuncia** (flags 0x8400) y
**contesta consultas SRV** del servicio en ~12 ms. Lo único que jamás
contesta son las **consultas A por el hostname personalizado**.

Matriz de pruebas (registro vía `DnsServiceRegister` idéntico al de la app,
consultas multicast reales escuchando en un socket 5353 con ReuseAddress):

| Registro con hostname | Consulta SRV del servicio | Consulta A del hostname |
|---|---|---|
| `prueba####.local` (inventado, como hace la app con el alias) | RESPONDIDA | **SILENCIO** |
| `CAMILO.local` (hostname real del equipo) | RESPONDIDA | **RESPONDIDA** (tipo A, y `ping CAMILO.local` resuelve) |

**Conclusión definitiva:** el responder mDNS de Windows solo sirve registros
A del **hostname real** del equipo. Un hostname inventado (el alias) queda
anunciado dentro del registro del servicio pero **nunca se responde a
consultas A directas** — que es exactamente lo que hace el navegador de una
tablet al abrir `http://canu.local:8080/`. Por eso el alias `.local` no
funcionó nunca, en ninguna red, y por eso una app de exploración mDNS sí
puede llegar a ver el servicio (PTR/SRV) aunque el navegador no resuelva.
`DnsServiceRegister` devuelve éxito igualmente (falso positivo confirmado).

Los factores ambientales eran reales pero secundarios: Chromium robando el
socket 5353 (impide TODO mDNS mientras dura) y registros zombi de pruebas
anteriores (renombran la instancia a `Open Folder(n)`, cosmético).

**Camino de arreglo (requiere enmienda — contrato LOCKED
`network-addressing.md` v1.2.0, sección PublishAlias exige
`hostname: <alias>.local`):** publicar el servicio con
`hostname: <computername>.local` y presentar la "dirección para estudiantes"
como `http://<computername>.local:<puerto>/`. Validado en el PC; queda
pendiente validar desde un cliente Android real (prueba end-to-end con
registro keep-alive en `CAMILO.local` puerto 8080 + HFS sirviendo).

La "dirección del equipo" (`http://camilo:8080/`, sin `.local`) sigue siendo
un caso aparte (DNS del router) y no tiene arreglo posible desde la app.

### Medición del lado del celular (misma mañana, hotspot "Estofadito 4")

Con el registro `CAMILO.local` activo y verificado en el PC, y un capturador
en 5353 comprobadamente operativo (registró las consultas del propio
resolver), el usuario intentó abrir `http://camilo.local:8080/` y
`http://canu.local:8080/` desde el celular, dos veces cada una.

**Resultado: cero paquetes mDNS del celular llegaron al PC.** Ni consultas A,
ni PTR, ni nada desde ninguna otra IP durante toda la ventana.

Implicación: en esta red y con este celular, las consultas ni siquiera salen
del teléfono o el hotspot las filtra. **Ningún software en el PC (plugin de
HFS, responder propio, etc.) puede contestar consultas que nunca llegan** —
la idea de arreglarlo con un plugin queda refutada por medición en este
escenario. Nota: si el celular que prueba es el MISMO que da el hotspot, ese
caso es el peor posible (el host del hotspot no hace mDNS como cliente normal
sobre su propia AP).

Pendiente decisivo: repetir la prueba (a) desde OTRO dispositivo conectado al
hotspot, y (b) sobre un router real. Si en router real las consultas llegan,
la enmienda "hostname real" (`<computername>.local`) hace funcionar la
dirección `.local` para clientes Android modernos; el respaldo universal
sigue siendo el QR con la IP que la app ya muestra.

---

## CAUSA RAÍZ FINAL (2026-08-05, tarde): unicast vs multicast

Probado con una segunda tablet (10.28.102.115) en el mismo hotspot, con un
**responder mDNS propio** de prueba (PowerShell, socket 5353 con
`ReuseAddress` conviviendo con Dnscache) que contesta consultas `A`:

```
11:15:15.725 <<< CONSULTA EXTERNA de 10.28.102.115:13810: aula.local (tipo 1)
11:15:15.736 >>> RESPONDIDO unicast a 10.28.102.115:13810: aula.local -> 10.28.102.44
```

**La tablet abrió `http://aula.local:8080/` correctamente.** Primera vez que
una dirección por nombre funciona en este proyecto.

### El mecanismo exacto

Las tablets Android emiten **"legacy unicast queries"**: consultas mDNS desde
un puerto efímero (no 5353), con flags `0x0100`, dirigidas a 224.0.0.251.
Según RFC 6762 §5.1 la respuesta a ese tipo de consulta debe enviarse por
**unicast al puerto de origen**. Medición en este PC:

```
Consulta legacy unicast por camilo.local desde puerto efimero 61060
  Respuesta UNICAST al puerto efimero : NO
  Respuesta MULTICAST a 224.0.0.251   : SI
```

**Windows (Dnscache) responde SIEMPRE por multicast, nunca por unicast.** En
una red que filtra multicast entre clientes (hotspot con AP isolation, y
muchos routers escolares con "client isolation"), esa respuesta jamás llega
a la tablet — mientras que el unicast sí pasa, que es exactamente por qué la
dirección IP siempre funcionó.

### Consecuencias

1. Explica TODOS los síntomas: IP funciona (unicast), `.local` no (multicast),
   y el PC se resuelve a sí mismo sin problema (no cruza la red).
2. **La Enmienda 4 (publicar con `<computername>.local`) es necesaria pero
   NO suficiente.** Corrige el registro `A` inexistente, pero la respuesta
   sigue saliendo por multicast: en este hotspot `camilo.local` no cargó
   desde la tablet. Solo funcionará en redes que no filtren multicast.
3. **Un responder propio en la app sí resuelve el caso completo**, y además
   puede contestar CUALQUIER nombre — lo que permitiría recuperar el alias
   personalizable (`clase.local`) que la Enmienda 4 retiró.
4. Un plugin de HFS no aporta nada aquí: el problema es de red, no de HTTP.

### Notas de implementación para el responder

- Convive con Dnscache en 5353 usando `SO_REUSEADDR` + unirse al grupo
  224.0.0.251 (verificado funcionando junto a svchost).
- Distinguir consulta legacy (puerto origen != 5353) → responder unicast al
  puerto origen, con la sección Question copiada y TTL corto (10 s);
  consulta normal → responder multicast con cache-flush y TTL 120 s.
- Riesgo conocido: si Chromium acapara el socket 5353 el bind puede fallar;
  la app debe degradar explícitamente a IP (constitución §3.7, "degradación
  explícita"), nunca fingir que la dirección por nombre está disponible.
- Sin dependencias nuevas: `System.Net.Sockets` de la BCL.
