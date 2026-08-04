# Resultados de aceptación — shell y ciclo de vida

Status: Ready for human execution
Version: 0.3.0
Last updated: 2026-08-04

Este documento guía la primera prueba humana de Open Folder. La evidencia
automatizada está registrada; los resultados manuales permanecen pendientes
hasta probar el programa en un computador del profesor y al menos una tablet.

## Paquete bajo prueba

- Plataforma: Windows 10/11 de 64 bits.
- Ejecutable portable:
  `artifacts/human-test/open-folder/OpenFolder.exe`.
- Motor incluido: HFS 3.2.2, validado mediante el checksum bloqueado del
  manifest.
- El portable es autocontenido: no requiere instalar .NET.
- No es todavía el instalador final ni una release firmada.

Antes de probar, conecta el computador y las tablets a la misma LAN. Open Folder
admite perfiles de Windows **Privado** y **Público**; en una red Pública muestra
una advertencia adicional antes de compartir. No abras puertos en el router, no
actives port forwarding y comparte únicamente material no sensible.

## Registro de ambientes

| Ambiente | Versión/modelo | Navegador | Red | Resultado |
|---|---|---|---|---|
| Profesor 1 | Windows 10 x64 | No aplica | Pendiente | Pendiente |
| Profesor 2 | Windows 11 x64 | No aplica | Pendiente | Pendiente |
| Tablet 1 | Pendiente | Chrome/Edge | Misma LAN | Pendiente |
| Tablet 2 | Pendiente | Safari u otro | Misma LAN | Pendiente |
| Smoke local | Windows build 26200 x64 | HTTP local | `Estofadito 4`, Pública | Aprobado |

## Recorrido humano principal

1. Ejecuta `OpenFolder.exe` y acepta el aviso de HTTP solo si usarás material de
   clase no sensible.
2. Confirma que la ventana aparece con **Compartiendo** o, si no hay una red
   local compatible, con **Sin red local compatible** y sin direcciones
   anunciadas.
3. Comprueba que existe
   `Documentos\Open Folder\Compartidos`.
4. Prueba primero la dirección **Nombre del equipo** y después la dirección IP
   desde una tablet en la misma LAN. La IP debe seguir funcionando aunque el
   nombre no resuelva.
5. Agrega un archivo con el botón **Agregar archivos** y otro mediante
   arrastrar y soltar. Comprueba desde la tablet que ambos se listan y descargan.
6. Crea una carpeta, ábrela, renombra un elemento con `F2` y prueba eliminarlo
   con `Supr`; la eliminación debe pedir confirmación y enviarlo a la Papelera.
7. Guarda un alias válido, por ejemplo `matematicas-7`, y prueba tanto el alias
   como la IP. Si el alias no resuelve, la IP debe seguir funcionando.
8. Pulsa **Detener servicio**, confirma que la tablet deja de acceder y vuelve a
   iniciarlo. El estado solo debe decir **Compartiendo** cuando responda.
9. Abre `OpenFolder.exe` una segunda vez. Debe enfocarse la ventana existente,
   sin iniciar otro servicio.
10. Cierra Open Folder y confirma que la dirección deja de responder en menos
    de 5 segundos. Ábrelo otra vez y confirma que conserva archivos y alias.

## Matriz de criterios

| Criterio | Evidencia automatizada | Verificación humana | Resultado |
|---|---|---|---|
| AC-1 inicio listo | Bootstrap, HFS y ventana | Pasos 1–2 | Pendiente |
| AC-2 instancia única | `SingleInstanceTests` | Paso 9 | Pendiente |
| AC-3 carpeta persistente | Settings y catálogo | Pasos 3 y 10 | Pendiente |
| AC-4 copiar por drag-and-drop | Copia transaccional y ventana | Paso 5 | Pendiente |
| AC-5 progreso/cancelación | `CopyOperationTests` | Copiar un archivo grande y cancelar | Pendiente |
| AC-6 organización local | Catálogo, mutaciones y Papelera | Paso 6 | Pendiente |
| AC-7 direcciones visibles | Alias, hostname, IP y reconciliación | Pasos 2 y 4 | Smoke hostname/IP aprobado; tablet pendiente |
| AC-8 alias persistente | Settings y ViewModel | Pasos 7 y 10 | Pendiente |
| AC-9 puerto alternativo | Selección de puerto | Ocupar 8080 antes de abrir y revisar la URI | Pendiente |
| AC-10 control manual | Estado y reconciliación | Paso 8 | Pendiente |
| AC-11 cierre controlado | Lifecycle y EngineGroup | Paso 10 | Pendiente |
| AC-12 solo lectura remoto | Matriz E2E HFS | Descargar; no debe haber controles de escritura | Pendiente |
| AC-13 orientación de red | Selección Público/Privado y advertencia | Probar en una segunda red Pública/Privada | Smoke Público aprobado; humano pendiente |
| AC-14 aviso de HTTP | Bootstrap y ventana | Paso 1 | Pendiente |
| AC-15 conflictos | Servicios de copia/renombrado | Usar un nombre existente | Pendiente |
| AC-16 cierre durante copia | Ventana y cancelación | Cerrar durante una copia grande | Pendiente |
| AC-E1 fallo de inicio | Bootstrap e integridad | Opcional: copia incompleta del paquete | Pendiente |
| AC-E2 caída del motor | Health y reconciliación | Opcional: finalizar HFS | Pendiente |
| AC-E3 alias inválido | Validación y ViewModel | Probar vacío, mayúsculas y guion final | Pendiente |
| AC-E4 Papelera no disponible | Contrato de mutación | Automática; manual opcional | Pendiente |
| AC-E5 escape por enlace | Confinamiento adversarial | Automática; manual opcional | Pendiente |
| AC-E6 sin red compatible | Bootstrap y reconciliación | Paso 2 sin LAN compatible | Automatizada; humano pendiente |
| AC-E7 copia recursiva | Copia y confinamiento | Arrastrar Compartidos dentro de sí misma | Pendiente |
| AC-E8 fallo de almacenamiento | Fault injection | Automática; manual opcional | Pendiente |
| AC-E9 settings corruptos | `SettingsStoreTests` | Opcional: invalidar settings | Pendiente |
| AC-E10 motor huérfano | Lease y recuperación | Automática; manual opcional | Pendiente |
| AC-E11 hostname inválido | Constructor y degradación | Automática; manual opcional | Aprobado automático |
| AC-NF1 inicio | 100 ciclos, umbral aprobado | Observar tiempo de apertura | Pendiente |
| AC-NF2 interfaz | 1.000 elementos/100 interacciones | Navegar carpeta grande | Pendiente |
| AC-NF3 concurrencia | 30 descargas de 10 MB | Repetir con tablets disponibles | Pendiente |

## Evidencia automatizada del 2026-08-04

- Suite completa: 155 pruebas superadas, 0 fallidas y 2 omitidas por
  condiciones explícitas del entorno.
- Smoke test del portable sobre `Estofadito 4`, perfil Windows **Público**:
  apareció la advertencia, la ventana mostró `http://camilo:8080/`, HFS escuchó
  exclusivamente en `10.186.222.44:8080` y tanto el hostname como la IP
  respondieron HTTP 200. La aplicación y el motor cerraron limpiamente al
  terminar la prueba.
- Rendimiento opt-in: 3 de 3 pruebas superadas.
- Inicio: 100 ciclos cumplieron el umbral de AC-NF1.
- Interfaz: 1.000 elementos y 100 interacciones cumplieron AC-NF2.
- Transferencia: 30 descargas concurrentes de 10 MB terminaron sin errores.

## Cómo registrar hallazgos

Para cada problema anota: paso, resultado esperado, resultado observado,
Windows/tablet/navegador, perfil de red y una captura si aporta contexto. No
incluyas rutas completas, nombres sensibles ni contenido de archivos.
