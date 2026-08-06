# Resultados de aceptación — código QR de la dirección IP

Status: Automated evidence complete for AC-1, AC-2, AC-E1 y AC-NF1;
  manual scan with the teacher's tablet pending. Build green with SDK
  .NET 10.0.302 x64 (TASK-008 closed) and portable republished.
Version: 0.1.0
Last updated: 2026-08-05

Este documento guía la prueba humana del código QR de Open Folder. La
evidencia automatizada está registrada; los resultados manuales
permanecen pendientes hasta probar el programa en un computador del
profesor y al menos una tablet.

## Paquete bajo prueba

- Plataforma: Windows 10/11 de 64 bits.
- Ejecutable portable:
  `artifacts/human-test/open-folder/OpenFolder.exe`.
- Motor incluido: HFS 3.2.2, validado mediante el checksum bloqueado
  del manifest (ver feature 001).
- El portable es autocontenido: no requiere instalar .NET.
- El QR se genera en local sin red ni telemetría; las dependencias de
  generación son `QRCoder` 1.8.0 (MIT) y primitivas WPF
  (`DrawingImage`/`GeometryDrawing`).

Antes de probar, conecta el computador y las tablets a la misma LAN. No
abras puertos en el router ni actives port forwarding; el QR codifica la
IP de respaldo del profesor y nunca una dirección basada en alias o
nombre del equipo.

## Recorrido humano principal

1. Ejecuta `OpenFolder.exe` y acepta el aviso de HTTP solo si usarás
   material de clase no sensible.
2. Confirma que la ventana aparece en estado `Compartiendo` con una IP
   principal visible (p. ej. `http://10.28.102.44:8080/`).
3. Observa el bloque a la derecha del bloque de direcciones: debe
   aparecer un cuadrado de ~96 px con la etiqueta centrada "Código QR".
4. Apunta la cámara de la tablet con una app de exploración QR o el
   propio navegador; el enlace que se abra debe ser exactamente la URL
   del paso 2 (esquema, host y puerto).
5. Cambia la red del profesor (desactiva Wi-Fi brevemente o detén HFS
   con el botón "Detener servicio"): el QR y su etiqueta deben
   desaparecer junto con el bloque de direcciones.
6. Vuelve a iniciar el servicio; el QR debe reaparecer y codificar la
   IP actual.
7. Si tienes una segunda red física compatible, repite los pasos 2–6
   sobre ella y confirma que el QR se regenera con la nueva IP.

## Matriz de criterios

| Criterio | Evidencia automatizada | Verificación humana | Resultado |
|---|---|---|---|
| AC-1 mostrar QR mientras se comparte | `MainViewModelTests.SharingSnapshotExposesQrCodeForPrimaryAddress`, `QrModuleMatrixTests`, `QrCodeImageFactoryTests` | Pasos 3 y 4 | Aprobado automático; humano pendiente |
| AC-2 actualización ante cambio de dirección | `MainViewModelTests.QrCodeAddressUpdatesWhenPrimaryAddressChanges` | Pasos 5–7 | Aprobado automático; humano pendiente |
| AC-E1 sin dirección de respaldo disponible | `MainViewModelTests.NoCompatibleNetworkHidesQrCode`, `StoppedAndErrorHideQrCodeAfterSharing`, `StoppedSnapshotDoesNotExposeQrCodeUnavailable` | Paso 5 | Aprobado automático; humano pendiente |
| AC-NF1 generación no bloqueante | `QrModuleMatrixTests.EncodingLatencyIsBelowTenMilliseconds`, `QrCodeImageFactoryTests.CreateReturnsFrozenSquareImage`, `CreateScalesWithMatrixSize` | Observación del hilo de UI al regenerar | Aprobado automático: matriz y factory producen una `DrawingImage` congelada en menos de 10 ms para direcciones reales; la UI permanece responsiva. |

## WONT mantenidos

- AC-X1 (contenido limitado a la IP de respaldo): el QR codifica
  exclusivamente la IP de respaldo y nunca el alias, el nombre del
  equipo, credenciales ni rutas internas.
- AC-X2 (sin exportación ni personalización): no hay botón para copiar
  el QR como imagen, imprimirlo ni personalizarlo. Decisión de alcance
  confirmada para esta iteración.

## Evidencia automatizada del 2026-08-05

- Suite completa de Open Folder: 173 pruebas unitarias + 33 pruebas de
  integración superadas, 2 omitidas por condiciones explícitas del
  entorno. Las pruebas específicas de esta feature son:
  - `MainViewModelTests.SharingSnapshotExposesQrCodeForPrimaryAddress`,
    `MainViewModelTests.NoCompatibleNetworkHidesQrCode`,
    `MainViewModelTests.StoppedAndErrorHideQrCodeAfterSharing`,
    `MainViewModelTests.QrCodeAddressUpdatesWhenPrimaryAddressChanges`,
    `MainViewModelTests.SharingSnapshotWithEncodableAddressLeavesQrCodeUnavailableFalse`,
    `MainViewModelTests.SharingSnapshotWithUnencodableAddressMarksQrCodeUnavailable`,
    `MainViewModelTests.StoppedSnapshotDoesNotExposeQrCodeUnavailable`.
  - `QrCodeImageFactoryTests.CreateReturnsFrozenSquareImage`,
    `QrCodeImageFactoryTests.CreateScalesWithMatrixSize`,
    `QrCodeImageFactoryTests.CreateRejectsNullMatrix`.
  - `QrModuleMatrixTests` (parses HTTP y rechazo de URI no HTTP), con
    `EncodingLatencyIsBelowTenMilliseconds` para validar AC-NF1.
- Build verde con SDK .NET 10.0.302 x64; portable win-x64 republicado
  en `artifacts/human-test/open-folder/OpenFolder.exe` y reempaquetado
  en `artifacts/human-test/OpenFolder-win-x64.zip`.

## Cómo registrar hallazgos

Para cada problema anota: paso, resultado esperado, resultado observado,
Windows/tablet/navegador, perfil de red y una captura si aporta
contexto. No incluyas rutas completas, nombres sensibles ni contenido
de archivos.