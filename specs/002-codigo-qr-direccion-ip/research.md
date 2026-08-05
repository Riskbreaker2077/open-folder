# Research: generación de código QR en .NET/WPF sin dependencias nativas

Status: Approved
Last updated: 2026-08-05

## Context

`constitution.md` exige justificar toda dependencia nueva. Antes de fijar
`QRCoder` en `plan.md` hacía falta comparar contra las alternativas
razonables para generar un código QR desde `OpenFolder.Core`
(`net10.0-windows`, sin dependencias de WPF) y renderizarlo en
`OpenFolder.App` sin ampliar la superficie de la constitución (sin
`System.Drawing.Common`, sin plugins, sin llamadas de red).

## Evaluation criteria

- Sin dependencias transitivas pesadas ni nativas (coherente con "sin
  librería mDNS" y el resto de la filosofía de dependencias mínimas del
  proyecto).
- Licencia permisiva compatible con distribución del portable autocontenido.
- No requiere `System.Drawing.Common` para obtener la matriz de módulos
  (evita acoplar `OpenFolder.Core` a APIs de gráficos).
- Generación síncrona y rápida (encaja en el hilo de UI sin `Task.Run`).
- Superficie de API estable y madura, para no absorber mantenimiento de un
  algoritmo de corrección de errores propio.

## Options considered

### Option A: Implementar el codificador QR desde cero

- Description: escribir generación de matriz, polinomios Reed-Solomon,
  selección de versión/máscara y ECC dentro de `OpenFolder.Core`.
- Advantages: cero dependencias nuevas.
- Risks: alto: la especificación ISO/IEC 18004 es extensa; un error de
  máscara o de corrección de errores produce códigos que no escanean de forma
  intermitente, difícil de detectar sin un lector físico en cada build.
- Evidence: N/A (no hay implementación previa en el repositorio).
- Estimated effort: L (semanas, no encaja en "una tarea por sesión").

### Option B: Paquete NuGet `QRCoder`

- Description: usar `QRCodeGenerator`/`QRCodeData` de `QRCoder` para obtener
  la matriz booleana de módulos; renderizar a `DrawingImage` con WPF puro en
  `OpenFolder.App` (sin usar los renderers `System.Drawing`/`Bitmap` del
  propio paquete).
- Advantages: MIT, ampliamente adoptado en el ecosistema .NET, API estable y
  probada; el código propio no referencia `System.Drawing` en ningún punto
  (ni en `OpenFolder.Core` ni en el renderizado WPF de `OpenFolder.App`).
- Risks: dependencia externa nueva. Además, verificado contra la nuspec real
  de NuGet: para el asset que resuelve `net10.0-windows` (`net6.0`, el más
  cercano publicado por el paquete), `QRCoder` trae `System.Drawing.Common`
  como dependencia **transitiva obligatoria** — no existe forma de excluirla
  sin forzar manualmente el asset `.NETStandard1.3` (frágil, no soportado).
  Se acepta este riesgo: la app es exclusivamente Windows/WPF, donde
  `System.Drawing.Common` funciona sin las limitaciones que tiene en
  Linux/macOS sin `libgdiplus`, y el código propio nunca la invoca
  directamente. Mitigado fijando versión exacta en el `.csproj` y validando
  `dotnet.exe list package --vulnerable`.
- Evidence: paquete público en NuGet.org, código fuente abierto en GitHub.
- Estimated effort: S (una tarea de generación + una de renderizado).

## Recommendation

- Recommended option: Option B — `QRCoder`, usando solo
  `QRCodeGenerator`/`QRCodeData` (sin renderers basados en `System.Drawing`).
- Rationale: implementar un codificador QR propio es un esfuerzo e
  incompatible con "una tarea = un commit, máximo tres archivos"; `QRCoder`
  resuelve exactamente la parte de mayor riesgo (corrección de errores) con
  una licencia y huella de dependencias compatibles con el proyecto.
- Open risks: ninguno bloqueante; ver tabla de riesgos en `plan.md`.

## Human decision

- Status: Approved
- Decision: Option B — paquete NuGet `QRCoder`, versión fijada, solo
  `QRCodeGenerator`/`QRCodeData`.
- Decided by: Camilo Moreno
- Date: 2026-08-05
