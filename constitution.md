# Constitución del proyecto open-folder

Status: Approved — Gate 0 passed; amendment 1 approved
Version: 1.1.0
Last updated: 2026-08-10

## 1. Misión y alcance permanente

`open-folder` permite que un profesor comparta archivos desde un computador
hacia tablets conectadas a la misma red local. El profesor interactúa con una
ventana similar a una carpeta; los estudiantes escriben una dirección de
intranet en el navegador y descargan los archivos disponibles.

El producto debe funcionar sin Internet durante la operación normal. No es un
servicio en la nube, una plataforma académica, una herramienta de sincronización
ni un sustituto general de un servidor de archivos institucional.

## 2. Roles y límites de confianza

| Rol | Capacidades base | Límite |
|---|---|---|
| Profesor/operador local | Añadir, organizar y retirar contenido compartido; iniciar y detener el servicio | Opera únicamente desde el computador servidor |
| Estudiante/cliente LAN | Navegar y descargar contenido publicado | Solo lectura; sin administración ni mutaciones |
| Motor HFS 3 | Servir contenido autorizado y aplicar controles HTTP | Proceso interno; no define por sí solo la experiencia de escritorio |

La red escolar se considera **no confiable**: estar conectado a la LAN no
equivale a estar autorizado para administrar el servidor.

## 3. Principios de arquitectura

1. **Local-first y LAN-only.** El camino funcional principal no depende de
   Internet, cuentas externas, nube ni DNS público.
2. **Separación de responsabilidades.** La aplicación de escritorio gestiona la
   experiencia del profesor; HFS 3 funciona como motor aislado de transferencia.
3. **HFS 3 sin fork en el MVP.** Se integra como proceso separado y versionado.
   Las personalizaciones se realizan mediante interfaces soportadas, configuración
   o frontend propio; no mediante cambios improvisados en el núcleo.
4. **Mínimo privilegio.** Los estudiantes reciben solo las capacidades necesarias
   para listar y descargar contenido publicado.
5. **Raíz compartida única.** El servidor expone exclusivamente una carpeta
   dedicada. Ninguna ruta del sistema se comparte implícitamente.
6. **Estado comprensible.** La interfaz siempre muestra si el servicio está
   detenido o compartiendo, cuál es la dirección utilizable y qué carpeta está
   expuesta.
7. **Degradación explícita.** Si el nombre amigable no se resuelve, la aplicación
   muestra una dirección IP de respaldo; nunca finge que el servicio está
   disponible.
8. **Contratos antes de código.** Las interfaces entre la aplicación de
   escritorio, HFS 3 y el navegador se documentan y bloquean antes de implementar.

## 4. Stack y decisiones bloqueadas

| Capa | Decisión | Estado y razón |
|---|---|---|
| Motor de archivos | HFS 3, versión estable fijada y verificada | LOCKED — reutiliza capacidades maduras de transferencia y permisos |
| Motor prohibido | HFS 2.x | LOCKED — no mantenido y con vulnerabilidades graves conocidas |
| Integración | HFS 3 como proceso separado, no fork, para el MVP | LOCKED — facilita actualizar el motor y reduce divergencia |
| Protocolo de cliente | HTTP(S) servido dentro de la LAN | LOCKED — acceso desde navegador sin app en tablets |
| Descubrimiento | Nombre local personalizable más dirección IP de respaldo | LOCKED — experiencia sencilla con ruta de recuperación |
| Almacenamiento | Carpeta física dedicada en el computador del profesor | LOCKED — fuente única y auditable |
| Sistema operativo inicial | Windows 10/11 de 64 bits | LOCKED — plataforma confirmada para el MVP |
| Shell de escritorio | C# 14, .NET 10 LTS y WPF | LOCKED — integración directa con Windows, drag-and-drop y publicación autocontenida |
| Nombre y puerto | `http://<alias>.local:8080`, alias inicial `clase`, con IP local de respaldo | LOCKED — evita privilegios y conflictos del puerto 80; si 8080 está ocupado se elige otro puerto y se muestra explícitamente |
| Transporte inicial | HTTP dentro de la LAN | LOCKED — limitado a material educativo no sensible, sin credenciales ni mutaciones remotas |
| Empaquetado | Paquete portable y ejecutable único autocontenido | LOCKED — se publicarán ambos formatos desde el mismo commit y build verificados; ninguno modifica el sistema como un instalador |
| Pruebas | Unitarias, integración con HFS 3 y pruebas E2E en navegador | LOCKED — cada contrato y criterio MUST necesita evidencia |

No se iniciará la primera especificación mientras una decisión `[PENDING]`
afecte su alcance.

## 5. Restricciones de seguridad

Estas reglas son no negociables para todo código y configuración:

1. **Exposición de red:** escuchar únicamente en interfaces locales aprobadas.
   Está prohibido configurar port forwarding, UPnP, NAT-PMP, túneles públicos o
   publicación automática a Internet.
2. **Administración local:** las operaciones administrativas se aceptan solo desde
   el computador servidor mediante un canal local autenticado. Nunca se expone el
   panel administrativo sin protección a la LAN.
3. **Autorización explícita:** toda operación remota se deniega por defecto. El
   perfil de estudiante solo puede listar y descargar.
4. **Confinamiento de rutas:** canonicalizar cada ruta antes de acceder al disco y
   comprobar que permanece bajo la raíz compartida. Rechazar `..`, rutas
   absolutas, nombres reservados y enlaces simbólicos/junctions que escapen de la
   raíz.
5. **Integridad de HFS:** distribuir únicamente una versión de HFS 3 fijada,
   obtenida de una fuente oficial y verificada mediante checksum. Las
   actualizaciones requieren pruebas de compatibilidad antes de empaquetarse.
6. **Plugins:** deshabilitados por defecto. Solo se admite un plugin oficial cuando
   esté justificado en un plan, revisado y aprobado.
7. **Entradas no confiables:** validar y limitar nombres, tamaños, conteos,
   cabeceras, parámetros y rutas en todos los límites externos.
8. **Contenido pasivo:** compartir un archivo nunca implica ejecutarlo, interpretarlo
   en el servidor ni abrirlo automáticamente en el computador del profesor.
9. **Navegador:** usar políticas de contenido restrictivas, escapar nombres y
   metadatos, y enviar `X-Content-Type-Options: nosniff`. El contenido no confiable
   se descarga como adjunto cuando mostrarlo en línea aumente el riesgo.
10. **Secretos:** no incluir contraseñas, claves o tokens en código, repositorio,
    argumentos de proceso visibles o registros.
11. **Registros mínimos:** no registrar contenido, credenciales, rutas absolutas ni
    nombres de archivo potencialmente sensibles. Los registros operativos deben
    tener retención limitada y poder desactivarse.
12. **Errores seguros:** nunca mostrar trazas, rutas internas, configuración o
    detalles del proceso HFS a clientes remotos.
13. **CORS y CSRF:** no usar CORS comodín para administración. Toda mutación
    administrativa basada en HTTP requiere autenticación y protección CSRF.
14. **Disponibilidad:** establecer límites de conexiones, tamaño de solicitudes,
    tiempo y velocidad para impedir que un cliente de la LAN agote los recursos.
15. **Datos permitidos:** la aplicación debe advertir que solo se publique material
    destinado a los estudiantes. No se compartirán notas, credenciales, expedientes
    ni información personal sensible mediante el MVP.
16. **Sin telemetría obligatoria:** la operación local no envía nombres de archivo,
    direcciones de clientes ni métricas a terceros.

Línea base: prevenir como mínimo path traversal (CWE-22), control de acceso
incorrecto (CWE-284), XSS (CWE-79), inyección de comandos (CWE-78), exposición
de información (CWE-200), SSRF (CWE-918) y consumo no controlado de recursos
(CWE-400).

## 6. Requisitos de calidad globales

- El cierre normal de la aplicación detiene el servicio y deja de compartir.
- El alias local acepta letras ASCII minúsculas, números y guiones; la interfaz
  rechaza nombres inválidos antes de iniciar el servicio.
- La aplicación comprueba el puerto antes de iniciar. Usa 8080 por defecto y, si
  está ocupado, selecciona un puerto disponible y actualiza todas las direcciones
  visibles.
- Un fallo del motor debe mostrarse al profesor sin exponer detalles a estudiantes.
- La interfaz web debe ser táctil y utilizable en orientación vertical y horizontal.
- Las acciones destructivas locales requieren confirmación y no se habilitan de
  forma remota.
- Toda feature debe incluir estados vacío, carga, error y desconexión cuando
  correspondan.
- Los criterios de rendimiento se definen numéricamente en cada `spec.md`, usando
  hardware y tamaños de archivo representativos del colegio.
- La accesibilidad de las interfaces nuevas apunta a WCAG 2.2 AA cuando sea
  aplicable.
- La interfaz del usuario se presenta en español; identificadores internos y código
  pueden escribirse en inglés de forma consistente.

## 7. Convenciones

- Documentos y directorios: `kebab-case`.
- Features: `NNN-nombre-corto`, iniciando en `001`.
- Criterios: `AC-1`, `AC-2`; errores: `AC-E1`; no funcionales: `AC-NF1`.
- Tareas: `TASK-001`, `TASK-002`.
- Decisiones: `ADR-0001-titulo.md` cuando una decisión trascienda una sola feature.
- Código: nombres en inglés; textos visibles al usuario en español.
- Versiones de especificación: SemVer y fecha ISO `YYYY-MM-DD`.

Convenciones C#:

- `PascalCase` para tipos, propiedades, eventos y métodos públicos.
- `camelCase` para variables locales y parámetros.
- Campos privados con prefijo `_` y `camelCase`.
- Nullable reference types y analizadores habilitados; las advertencias se tratan
  como errores en CI.
- No usar `async void` salvo manejadores de eventos de WPF.

## 8. Patrones prohibidos

- HFS 2 o código copiado de HFS 2.
- Servir una unidad, perfil de usuario o carpeta elegida mediante entrada remota.
- Construir rutas concatenando texto proporcionado por el cliente.
- Ejecutar comandos de shell formados con nombres de archivos o parámetros externos.
- Confiar en extensiones de archivo como único control de tipo o seguridad.
- Ejecutar HFS con permisos de administrador sin necesidad documentada.
- Descargar o actualizar HFS automáticamente durante una clase.
- Activar acceso de escritura para estudiantes por conveniencia.
- Ocultar fallos de descubrimiento, firewall o arranque detrás de un estado
  “Compartiendo” incorrecto.
- Añadir abstracciones, dependencias o plugins sin trazabilidad a un plan aprobado.
- Modificar contratos durante implementación sin ejecutar el flujo `/sdd:amend`.
- Cambiar una especificación para encubrir drift ya implementado.

## 9. Estructura del repositorio

```text
/
├── AGENTS.md
├── README.md
├── constitution.md
├── specs/
│   ├── README.md
│   ├── decisions/
│   │   └── adr-0001-foundation-architecture.md
│   ├── _templates/
│   │   └── feature/
│   │       ├── spec.md
│   │       ├── research.md
│   │       ├── plan.md
│   │       ├── data-model.md
│   │       ├── contracts/
│   │       │   └── api.md
│   │       ├── tasks.md
│   │       └── decision-log.md
│   └── archive/
├── src/                 # Se crea únicamente después de planes aprobados
└── tests/               # Organización final definida por el stack elegido
```

## 10. Licencias y procedencia

- Open Folder se distribuye bajo GNU GPL-3.0-only. La distribución conserva
  el texto completo de la licencia y ofrece el código fuente correspondiente
  mediante el repositorio público asociado a cada release.
- HFS 3 se distribuye bajo GPL-3.0. El empaquetado debe conservar avisos,
  licencia y obligaciones aplicables.
- Los componentes de terceros deben registrarse con versión, licencia, fuente y
  checksum.
- No se copiará código de HFS 3 dentro de código propietario sin revisar primero
  las consecuencias de GPL-3.0.
- Referencias oficiales:
  - https://github.com/rejetto/hfs
  - https://github.com/rejetto/hfs/wiki/Security

## 11. Gobernanza SDD

- La constitución cambia solo por una decisión fundamental aprobada.
- Todo cambio incrementa su versión y documenta motivo e impacto.
- `spec.md`, `plan.md` y `tasks.md` requieren aprobación humana independiente.
- Los contratos quedan `LOCKED` después del Gate 2.
- Un cambio de requisito aprobado se propaga en orden:
  `spec → plan → contracts/data-model → tasks → código`.
- Cada `[MUST]` debe enlazar una prueba y un archivo de implementación en Gate 5.

## 12. Gate 0

Para aprobar la versión 1.0.0:

- [x] Confirmar Windows 10/11 de 64 bits como plataforma del MVP.
- [x] Usar C# 14, .NET 10 LTS y WPF.
- [x] Definir alias `.local`, puerto 8080 por defecto, cambio por colisión e IP
  de respaldo.
- [x] Usar HTTP en la LAN solo para material educativo no sensible, sin
  credenciales ni mutaciones remotas.
- [x] Publicar paquete portable y ejecutable único autocontenido.
- [x] Restricciones de seguridad revisadas y aceptadas por el responsable del
  proyecto el 2026-08-03.
- [x] Integrar HFS 3 como proceso interno separado y administrado por la
  aplicación.

Hasta completar esta lista, el proyecto permanece en Fase 0 y no se genera una
feature implementable.

## 13. Historial de cambios

### 1.1.0 — 2026-08-10

- Enmienda 1 aprobada por el responsable del proyecto.
- Open Folder adopta GNU GPL-3.0-only, la misma licencia base de HFS 3.
- El formato “instalador” se sustituye por un ejecutable único autocontenido:
  no instala componentes, no requiere privilegios administrativos y conserva
  el mismo comportamiento que el paquete portable.
- Impacto: cambian la nomenclatura de distribución, el README y los artefactos
  de release. No cambian código funcional, contratos, permisos, exposición de
  red, almacenamiento, HFS ni criterios de aceptación de las features 001/002.
- Decisión completa: `specs/decisions/adr-0002-licencia-y-distribucion.md`.

### 1.0.0 — 2026-08-03

- El responsable del proyecto aprobó todas las restricciones de seguridad.
- Gate 0 completado; la constitución pasa a estado `Approved`.
- El proyecto queda habilitado para iniciar la Fase 1 de la primera feature.

### 0.3.0 — 2026-08-03

- Se eligieron C# 14, .NET 10 LTS y WPF para la interfaz de Windows.
- Se aprobó HTTP para el MVP, restringido a material educativo no sensible.
- Se confirmó HFS 3 como proceso interno separado, empaquetado y administrado por
  la aplicación.

### 0.2.0 — 2026-08-03

- Se confirmó Windows 10/11 de 64 bits como plataforma inicial.
- Se definió el alias personalizable `.local`, puerto 8080 por defecto y
  dirección IP de respaldo.
- Se confirmó la distribución simultánea como aplicación portable e instalador.

### 0.1.0 — 2026-08-03

- Borrador inicial de la constitución y apertura del Gate 0.
