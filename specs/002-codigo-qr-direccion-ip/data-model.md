# Data model: Código QR de la dirección IP

Status: Approved — Gate 2 passed
Version: 0.1.0
Last updated: 2026-08-05

## Applicability

No aplica: esta feature no persiste datos ni introduce entidades nuevas. El
único insumo es `RuntimeSnapshot.PrimaryIpAddress` (feature 001), y la matriz
de módulos QR es un valor derivado y transitorio, recalculado en memoria a
partir de cada snapshot; no se guarda en disco, configuración ni caché entre
ejecuciones.
