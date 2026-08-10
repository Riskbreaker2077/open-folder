# Decision log: Código QR de la dirección IP

## 2026-08-05 — Contenido, visibilidad y dependencia del QR

- Context: la feature 001 marcó el código QR explícitamente `[WONT]`. Al
  retomarlo como feature propia, hacían falta tres decisiones de alcance antes
  de redactar `spec.md`.
- Options:
  1. Contenido: codificar la misma dirección mostrada en pantalla (alias
     `.local` con fallback a IP) vs. codificar siempre la IP de respaldo.
  2. Visibilidad: siempre visible mientras se comparte vs. bajo demanda con
     botón.
  3. Dependencia de generación: proponer una librería concreta en `plan.md`
     (ej. QRCoder) vs. que el humano indique otra.
- Decision: (1) siempre la IP de respaldo, ignorando el alias `.local`; (2)
  siempre visible automáticamente mientras el estado es `Sharing`, sin botón;
  (3) el agente propone la librería en `plan.md` para aprobación en Gate 2.
- Rationale: la IP de respaldo es la dirección de máxima compatibilidad de
  escaneo (no depende de resolución mDNS); mostrarla siempre evita un paso
  manual adicional para el profesor; delegar la elección de librería al plan
  respeta el flujo SDD (dependencias se justifican en `plan.md`, no en
  `spec.md`).
- Impact: `spec.md` (Corrected assumptions, AC-1, AC-X1, Out of scope).
- Decided by: Camilo Moreno (vía respuestas a preguntas de aclaración).

## 2026-08-05 — Corrección: System.Drawing.Common es dependencia transitiva de QRCoder

- Context: al iniciar TASK-002 se verificó la nuspec real de `QRCoder` 1.8.0
  en NuGet (no disponible al redactar `plan.md`/`research.md` originalmente).
  El asset `net6.0` — el que NuGet resuelve para un consumidor
  `net10.0-windows`, al no existir un asset `net7.0`+ explícito — declara
  `System.Drawing.Common` como dependencia obligatoria. Solo el asset
  `.NETStandard1.3` la evita, pero NuGet no lo elegiría para este proyecto.
  `plan.md`/`research.md` afirmaban incorrectamente "sin dependencias
  transitivas" para esta ruta.
- Options: (a) aceptar la dependencia transitiva y corregir la
  documentación; (b) buscar una librería QR alternativa sin esa dependencia.
- Decision: (a) aceptar y corregir `plan.md`/`research.md`.
- Rationale: la app es exclusivamente Windows/WPF, donde
  `System.Drawing.Common` no tiene las limitaciones que sí tiene en
  Linux/macOS sin `libgdiplus`; el código propio (`QrModuleMatrix`,
  `QrCodeImageFactory`) no la referencia directamente en ningún punto; buscar
  una alternativa habría retrasado la feature sin reducir el riesgo real.
- Impact: `plan.md` (tabla de tecnología, tabla de riesgos), `research.md`
  (Option B, advantages/risks).
- Decided by: Camilo Moreno.

## 2026-08-10 — Gate 5

- Camilo Moreno aprobó Gate 5 después de revisar la auditoría documental y la
  evidencia automatizada de los 4 criterios `[MUST]`.
- La prueba humana adicional de escaneo permanece registrada como opcional y
  no bloquea el cierre aprobado.
