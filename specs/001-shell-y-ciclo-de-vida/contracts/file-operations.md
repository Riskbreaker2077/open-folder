# Contrato de operaciones de archivos

Status: LOCKED — Gate 2 passed
Version: 1.0.0

## Invariante de confinamiento

Toda ruta se combina desde la raíz y una ruta relativa validada, se
canonicaliza y se comprueba con comparación ordinal sin distinguir mayúsculas.
Se rechazan escapes, rutas de dispositivo, nombres reservados y cualquier
reparse point en origen, destino o ancestros relevantes.

## Copy

Input: uno o varios orígenes locales y directorio relativo de destino.

Comportamiento:

- copia, nunca mueve el original;
- rechaza copiar una carpeta dentro de sí o de sus descendientes;
- escribe en un temporal no presentado por la UI y lo promociona al terminar;
- muestra progreso después de 500 ms;
- permite cancelación y limpia el temporal;
- ante conflicto ofrece `Replace`, `KeepBoth`, `Cancel`; predeterminado
  `Cancel`.

`Replace` no elimina el destino hasta que la nueva copia está completa y puede
intercambiarse de forma segura.

## CreateDirectory

Input: directorio padre relativo y nombre válido.

Output: carpeta creada o error; nunca sustituye un elemento existente.

## Rename

Input: ruta relativa existente y nombre nuevo válido.

Output: elemento renombrado. Ante conflicto responde `NameConflict` y exige otro
nombre; nunca reemplaza.

## DeleteToRecycleBin

Input: ruta relativa existente y confirmación explícita.

Output: `Recycled` solo si Windows confirma el envío a la Papelera. Cualquier
fallo conserva el elemento; no existe borrado permanente alternativo.

## Errores

- `Files.OutsideRoot`
- `Files.ReparsePoint`
- `Files.InvalidName`
- `Files.RecursiveCopy`
- `Files.NameConflict`
- `Files.AccessDenied`
- `Files.StorageFull`
- `Files.Cancelled`
- `Files.RecycleUnavailable`

Los mensajes remotos nunca incluyen rutas internas. Los mensajes locales pueden
mostrar únicamente el nombre visible, no trazas.
