<div align="center">

<img src="docs/img/logo.png" alt="Open Folder" width="120">

# Open Folder

**Comparte material de clase con las tablets del salón. Sin internet, sin cables, sin instalar nada en las tablets.**

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011%20(x64)-0078D4)](https://github.com/Riskbreaker2077/open-folder/releases)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![Solo LAN](https://img.shields.io/badge/Alcance-solo%20red%20local-1E7F4E)](#seguridad-y-límites)

[Sitio del proyecto](https://riskbreaker2077.github.io/open-folder/) · [Descargas](https://github.com/Riskbreaker2077/open-folder/releases/latest)

</div>

---

## Qué hace

El profesor abre Open Folder en el computador del salón y arrastra ahí los
archivos de la clase. La aplicación muestra una dirección corta y un código QR.
Los estudiantes escriben esa dirección en el navegador de su tablet —o escanean
el QR— y descargan el material.

No se instala nada en las tablets. No hace falta internet: todo viaja por el
Wi-Fi del colegio. Cuando la clase termina, el profesor cierra la ventana y la
carpeta deja de estar disponible.

## Características

| | |
|---|---|
| **Dirección fácil de dictar** | `http://clase.local:8080` en vez de una IP. El alias es editable: escribe `sexto-a` y la dirección se vuelve `sexto-a.local`. |
| **Código QR** | Para las tablets que tienen cámara pero cuyos estudiantes se equivocan escribiendo direcciones. |
| **IP de respaldo** | Algunas redes escolares bloquean los nombres `.local`. La IP siempre aparece a un clic de distancia. |
| **Arrastrar y soltar** | Suelta archivos o carpetas sobre la ventana. También hay botón para agregar y para crear carpetas. |
| **Solo lectura para el estudiante** | Desde la tablet se puede ver y descargar. No se puede subir, renombrar ni borrar. |
| **Papelera, no borrado** | Eliminar desde la aplicación envía el elemento a la Papelera de Windows. Nunca hay borrado permanente. |
| **Guía integrada** | Un instructivo de cinco pasos aparece las primeras veces, y luego queda a un clic en el botón `?`. |
| **Dos formatos portables** | Hay un ZIP para ejecutar desde una carpeta o USB y un ejecutable único autocontenido; ninguno requiere instalación ni permisos de administrador. |

## Cómo se usa

<img src="docs/img/ventana.png" alt="Ventana principal de Open Folder" width="820">

**1. Conecta todo a la misma red.** El computador y las tablets deben estar en
el mismo Wi-Fi. Windows debe tener esa red marcada como **Privada** para que el
nombre corto funcione; si está como Pública, la aplicación avisa y ofrece la IP.

**2. Agrega el material.** Arrastra archivos sobre la ventana, o usa
**Agregar archivos**. Con **Nueva carpeta** puedes organizar por tema o curso.

**3. Comparte la dirección.** Dicta la dirección grande de arriba o proyecta el
código QR. Si el nombre no funciona en esa red, usa la **dirección IP de
respaldo**.

**4. Administra sobre la marcha.** Clic derecho sobre un archivo para abrir,
cambiar nombre o eliminar; también con `F2` y `Supr`, o con los botones de la
barra cuando hay algo seleccionado.

**5. Al terminar.** Pulsa **Detener servicio** o cierra la ventana. El material
queda guardado en tu computador, en `Documentos\Open Folder\Compartidos`.

<img src="docs/img/guia.png" alt="Guía de uso integrada" width="560">

## Descarga

Descarga desde la [página de releases](https://github.com/Riskbreaker2077/open-folder/releases/latest):

- **`OpenFolder-win-x64.exe`** — ejecutable único autocontenido. Lo descargas y
  lo abres; no instala componentes ni modifica Windows.
- **`OpenFolder-win-x64.zip`** — versión portable. Descomprime la carpeta y
  ejecuta `OpenFolder.exe` desde donde quieras, incluida una memoria USB.

Ambas versiones son autocontenidas: no requieren instalar .NET aparte.

La primera vez, Windows puede mostrar el aviso de SmartScreen porque el
ejecutable no está firmado. Elige **Más información → Ejecutar de todas formas**.
Windows también pedirá permitir la aplicación en el Firewall: acepta para redes
**privadas**.

## Seguridad y límites

Estas restricciones son deliberadas y están escritas en la constitución del
proyecto:

- **Solo red local.** La aplicación no abre puertos hacia internet, no configura
  port forwarding ni activa UPnP.
- **HTTP sin cifrar dentro de la LAN.** Está pensado para material de clase, no
  para datos sensibles. La aplicación lo advierte antes de compartir.
- **Solo lectura para los estudiantes.** No hay subida ni escritura remota.
- **Confinamiento de rutas.** Nunca se sirve contenido fuera de la carpeta
  compartida, ni siguiendo enlaces simbólicos que escapen de ella.
- **Sin telemetría.** No hay conexiones salientes necesarias para operar, ni
  registro de rutas completas o contenido de archivos.

## Compilar desde el código

Requiere el SDK de .NET 10 en Windows x64.

```powershell
dotnet build OpenFolder.sln
```

```powershell
dotnet test OpenFolder.sln
```

Versión portable autocontenida:

```powershell
dotnet publish src/OpenFolder.App/OpenFolder.App.csproj --configuration Release --runtime win-x64 --self-contained true --output artifacts/portable/open-folder
```

Ejecutable único:

```powershell
dotnet publish src/OpenFolder.App/OpenFolder.App.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true --output artifacts/single-file
```

`IncludeAllContentForSelfExtract` es obligatorio: sin él, el motor HFS queda
como carpeta `engines` junto al ejecutable en lugar de empaquetarse dentro, y
el `.exe` descargado por separado falla al arrancar.

`EnableCompressionInSingleFile` deja el ejecutable en 102 MB en vez de 229 MB.
El costo son unos 4,5 segundos adicionales la primera vez que se abre, mientras
el contenido se descomprime en la caché de `%TEMP%`; los arranques siguientes
tardan lo mismo que sin comprimir.

## Arquitectura

| Pieza | Rol |
|---|---|
| `src/OpenFolder.App` | Aplicación WPF: ventana, guía, arranque y adaptadores de Windows (mDNS, red, Papelera). |
| `src/OpenFolder.Core` | Lógica sin dependencias de UI: motor, archivos, red, ajustes, estado. |
| `engines/hfs` | HFS 3 empaquetado como proceso interno separado, el que sirve los archivos. |
| `tests/` | Pruebas unitarias y de integración. |

La transferencia se apoya en **HFS 3** ejecutándose como proceso hijo con una
configuración generada y verificada por la aplicación. HFS 2 está prohibido en
este proyecto.

## Desarrollo dirigido por especificación

Este repositorio sigue un flujo SDD estricto: la especificación es la fuente de
verdad y el código se ajusta a ella, no al revés.

- [`constitution.md`](constitution.md) — restricciones estables del proyecto.
- [`specs/`](specs/) — especificaciones, planes, contratos, tareas y
  trazabilidad de cada funcionalidad.
- [`AGENTS.md`](AGENTS.md) — reglas operativas para agentes de desarrollo.

Cambiar un criterio de aceptación aprobado, un contrato bloqueado o el límite
LAN-only exige una enmienda registrada con evaluación de impacto.

## Licencia

Open Folder se distribuye bajo la [GNU General Public License v3.0](LICENSE).
HFS 3 conserva su licencia, autoría y avisos de terceros dentro de
`engines/hfs/`.
