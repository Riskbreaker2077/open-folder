# Technical plan: Código QR de la dirección IP

Status: Approved — Gate 2 passed
Version: 0.1.0
Last updated: 2026-08-05

## Spec reference

Implements: `specs/002-codigo-qr-direccion-ip/spec.md`

## Architecture overview

La generación de la matriz de módulos QR es lógica pura y vive en
`OpenFolder.Core`, sin dependencias de WPF, a partir de la `PrimaryIpAddress`
ya presente en `RuntimeSnapshot`. `OpenFolder.App` traduce esa matriz a un
`ImageSource` de WPF y la expone desde `MainViewModel` como una propiedad
derivada (nula cuando no aplica), siguiendo el mismo patrón que
`AliasAddress`/`PrimaryIpAddress`. `MainWindow.xaml` enlaza un `Image` a esa
propiedad y oculta el control cuando es nula. No se crean componentes de
runtime, hilos de fondo ni cambios al motor HFS.

## Components

### QrModuleMatrix

- Responsibility: generar, a partir de una `Uri` HTTP absoluta, la matriz
  booleana de módulos de un código QR (sin ningún renderizado ni dependencia
  de gráficos).
- Location: `src/OpenFolder.Core/Networking/QrModuleMatrix.cs`
- Inputs: `Uri address` (no nulo, HTTP absoluto — mismo contrato que las
  direcciones de `RuntimeSnapshot`).
- Outputs: `QrModuleMatrix` inmutable (tamaño N×N, indexador `bool
  this[int row, int col]`, `Size`).
- AC coverage: AC-1, AC-2, AC-NF1

### MainViewModel.QrCodeAddress / QrCodeImage

- Responsibility: derivar del snapshot actual si corresponde mostrar QR
  (`State == Sharing` y `PrimaryIpAddress` no nula) y exponer la imagen lista
  para enlazar en XAML.
- Location: `src/OpenFolder.App/Presentation/MainViewModel.cs`
- Inputs: `RuntimeSnapshot` (vía `ApplySnapshot`/constructor).
- Outputs: `Uri? QrCodeAddress`; `ImageSource? QrCodeImage` (nulo cuando no
  aplica).
- AC coverage: AC-1, AC-2, AC-E1

### QrCodeImageFactory

- Responsibility: convertir un `QrModuleMatrix` en un `DrawingImage`
  congelado (`Freeze()`), sin `System.Drawing`, dibujando cada módulo oscuro
  como un rectángulo vectorial.
- Location: `src/OpenFolder.App/Presentation/QrCodeImageFactory.cs`
- Inputs: `QrModuleMatrix`, tamaño de módulo en píxeles (constante, 8px).
- Outputs: `ImageSource` (`DrawingImage`, congelado para uso seguro desde el
  hilo de UI).
- AC coverage: AC-1, AC-2, AC-NF1

### MainWindow QR display

- Responsibility: mostrar el `Image` enlazado a `QrCodeImage` junto a la
  dirección de respaldo existente; colapsarlo cuando la propiedad es nula.
- Location: `src/OpenFolder.App/Presentation/MainWindow.xaml`
- Inputs: `MainViewModel.QrCodeImage` vía binding.
- Outputs: control visible/colapsado.
- AC coverage: AC-1, AC-E1

## Technology choices

| Decision | Choice | Rationale | New dependency |
|---|---|---|---|
| Generación de matriz QR | Paquete NuGet `QRCoder` 1.8.0 (solo se referencian `QRCodeGenerator`/`QRCodeData`, nunca sus renderers de `System.Drawing`) | Implementar codificación Reed-Solomon y selección de versión/máscara desde cero es un algoritmo grande y crítico para la corrección (un error produce un QR que no escanea); `QRCoder` es MIT y ampliamente usado en el ecosistema .NET. **Trae `System.Drawing.Common` como dependencia transitiva** en el asset `net6.0` que resuelve `net10.0-windows` (no evitable sin forzar un asset no soportado); se acepta porque la app es Windows-only/WPF, donde esa librería no tiene las limitaciones que sí tiene en Linux/macOS, y el código propio nunca la invoca directamente. Ver `research.md`. | Sí — justificada: evita reimplementar un algoritmo de corrección de errores complejo y propenso a fallos sutiles para una feature de solo lectura/visualización. Incluye una dependencia transitiva (`System.Drawing.Common`) aceptada explícitamente, no solo la referencia directa. |
| Renderizado a imagen | Dibujo vectorial manual (`DrawingImage`/`GeometryDrawing`) en `OpenFolder.App`, no `System.Drawing` ni renderers de `QRCoder` | Mantiene `OpenFolder.Core` libre de WPF y evita agregar `System.Drawing.Common` (fuera de alcance en Windows-only, pero innecesario); reutiliza primitivas WPF ya disponibles | No |

## Integration points

- `RuntimeSnapshot` (feature 001): única fuente de `PrimaryIpAddress` y del
  estado `Sharing`; esta feature no modifica `RuntimeSnapshot` ni su
  contrato.
- `MainViewModel.ApplySnapshot`: punto existente donde se recalculan las
  propiedades derivadas del snapshot; se agregan `QrCodeAddress` y
  `QrCodeImage` a la lista de `Notify(...)`.

## AC coverage map

| AC | Component | Contract/Test |
|---|---|---|
| AC-1 | QrModuleMatrix, MainViewModel, MainWindow | `contracts/qr-code-generation.md`; `OpenFolder.Core.Tests` |
| AC-2 | MainViewModel.QrCodeAddress/QrCodeImage | `OpenFolder.Core.Tests` (ApplySnapshot con direcciones distintas) |
| AC-E1 | MainViewModel.QrCodeAddress/QrCodeImage | `OpenFolder.Core.Tests` (snapshots Starting/Stopped/Error/NoPrivateNetwork) |
| AC-NF1 | QrModuleMatrix, QrCodeImageFactory | `contracts/qr-code-generation.md`; benchmark manual documentado en `research.md` |

## Risks

| Risk | Likelihood | Impact | Mitigation | Verification |
|---|---|---|---|---|
| `QRCoder` arrastra `System.Drawing.Common` como dependencia transitiva obligatoria en `net10.0-windows` | High (confirmado en la nuspec de NuGet, no es hipotético) | Low (app Windows-only/WPF; sin las limitaciones de Linux/macOS; código propio no la invoca) | Referenciar únicamente `QRCodeGenerator`/`QRCodeData`; no usar `BitmapByteQRCode`/`ArtQRCode`; fijar versión exacta | Revisión de código; `dotnet.exe list package` muestra la cadena de dependencias; `dotnet.exe build` sin advertencias nuevas |
| QR ilegible en tablets reales (tamaño de módulo insuficiente, poca luz) | Medium | Medium | Tamaño de módulo fijo generoso (8px) y nivel de corrección de errores M; verificación humana escaneando con un dispositivo real | Publicación en `artifacts/human-test/` y prueba manual obligatoria (CLAUDE.md) |
| Versión de `QRCoder` sin mantenimiento futuro o con vulnerabilidad | Low | Low | Fijar versión exacta en el `.csproj`; sin actualizaciones automáticas | `dotnet.exe list package --vulnerable` |

## Technical out of scope

- Cualquier renderer de `QRCoder` basado en `System.Drawing` (Bitmap, PNG a
  disco, SVG).
- Ajuste dinámico del nivel de corrección de errores o del tamaño de módulo
  por configuración de usuario.
- Caché o persistencia de la imagen QR entre ejecuciones.

## Gate 2

- [x] Cada MUST está mapeado.
- [x] El plan cumple la constitución.
- [x] Los contratos incluyen entradas, salidas y errores.
- [x] El modelo cubre todas las entidades o declara "No aplica".
- [x] Todo riesgo de impacto High tiene mitigación.
- [x] No hay abstracciones o dependencias innecesarias.
- [x] Contratos marcados `LOCKED`.
- [x] Aprobado por: Camilo Moreno, 2026-08-05
