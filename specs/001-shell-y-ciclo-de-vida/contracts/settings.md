# Contrato de preferencias locales

Status: LOCKED — Gate 2 passed
Version: 1.0.0

## Load

Input: `%LOCALAPPDATA%\OpenFolder\settings.json` o ausencia del archivo.

Output:

- `Valid(settings)` cuando el documento cumple el modelo;
- `Defaulted(settings)` cuando no existe;
- `Recovered(settings, diagnosticId)` cuando está corrupto o no es válido.

Errores visibles: solo código y explicación en español. Las rutas completas y
el contenido inválido quedan fuera del mensaje.

## Save

Input: un `AppSettings` completamente validado.

Output: `Saved` únicamente después de reemplazo atómico confirmado.

Errores:

- `Settings.InvalidAlias`
- `Settings.InvalidPort`
- `Settings.InvalidFolder`
- `Settings.AccessDenied`
- `Settings.StorageFailure`

Ante cualquier error se conserva la última versión válida.

## JSON canónico

```json
{
  "schemaVersion": 1,
  "alias": "clase",
  "preferredPort": 8080,
  "sharedFolder": "C:\\Users\\Profesor\\Documents\\Open Folder\\Compartidos",
  "httpNoticeAccepted": false
}
```

El orden no es semántico. No se aceptan valores `null`.
