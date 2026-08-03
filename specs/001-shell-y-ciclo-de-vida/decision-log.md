# Registro de decisiones de la feature 001

## 2026-08-03 — Gate 1

- Spec v1.0.0 aprobada.
- La ventana principal no se crea cuando el motor falla durante bootstrap.

## 2026-08-03 — Preparación de Gate 2

- HFS fijado inicialmente en v3.2.2.
- Una instancia HFS por interfaz privada aprobada evita escuchar en interfaces
  no autorizadas y mantiene todas las direcciones alternativas utilizables.
- El alias usa DNS-SD/mDNS nativo de Windows; la IP es fallback obligatorio.
- Configuración por archivo y health check público; sin API administrativa.
- Persistencia JSON atómica y lease con verificación fuerte de propiedad.
- Sin paquetes NuGet de producción adicionales.

## 2026-08-03 — Gate 2

- Plan técnico v1.0.0 aprobado por el responsable del proyecto.
- Modelo aprobado y contratos v1.0.0 marcados `LOCKED`.
- Se habilita la Fase 3; cualquier cambio posterior de contrato requiere una
  enmienda SDD antes de modificar código.
