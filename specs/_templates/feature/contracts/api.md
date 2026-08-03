# Contract: <Nombre de interfaz>

Status: Draft
Lock status: UNLOCKED
Last updated: <YYYY-MM-DD>

## Interface

`<METHOD | IPC | EVENT> <name/path>`

## Authorization

<rol y condición exacta>

## Request

| Field | Type | Required | Constraints |
|---|---|---|---|
| <field> | <type> | <yes/no> | <constraints> |

## Success

- Result: <forma exacta>
- Status/code: <valor>

## Errors

| Status/code | Stable error code | Condition |
|---|---|---|
| <valor> | <CODE> | <condición> |

## Security properties

- <validación, límites, rutas, CSRF/CORS según corresponda>

## AC coverage

- <AC-1>: <relación>

## Lock

Después del Gate 2 cambiar `Lock status` a `LOCKED`. Cualquier modificación
posterior exige `/sdd:amend` y aprobación humana.
