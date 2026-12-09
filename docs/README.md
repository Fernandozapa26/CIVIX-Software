# Documentación de CIVIX

Los documentos oficiales del proyecto (formato APA, plantillas del programa ADSO) están en la carpeta
compartida **CIVIX SENA** de Google Drive. En el repositorio quedan la documentación técnica que
evoluciona con el código (ADR, API, modelo de datos y evidencias) y este índice.

Versión del producto descrita por los documentos: **1.1.0** (etiqueta `v1.1.0`).

| Código | Documento | Versión | Carpeta del Drive |
|---|---|---|---|
| IDX-01 | Índice Maestro y Control de Entregables | 1.1 | 00_Gobierno_Documental |
| INI-01 | Formulación y Constitución del Proyecto | 1.1 | 01_Inicio_y_Planeacion |
| GES-01 | Gestión de Interesados y del Proyecto | — | 01_Inicio_y_Planeacion |
| REQ-01 | Alcance y Especificación de Requisitos | 1.2 | 02_Requerimientos |
| REQ-02 | Backlog, Historias de Usuario y Casos de Uso | 2.2 | 02_Requerimientos |
| TRZ-01 | Matriz Maestra de Trazabilidad | 1.6 | 02_Requerimientos |
| DSN-01 | Diseño UX/UI | 2.2 | 03_Diseño |
| ARQ-01 | Arquitectura, Datos y Diseño Técnico | 1.2 | 03_Diseño |
| CAL-01 | Plan de Calidad, Pruebas y Aceptación | 2.3 | 04_Calidad |
| MAN-01 | Manual Técnico y de Operación | 1.2 | 05_Manuales |
| MAN-02 | Manual de Usuario | 2.3 | 05_Manuales |
| CIE-01 | Informe de Cierre y Entrega | 1.3 | 06_Cierre |
| EVA-02 | Lista de Chequeo Final | 09/12/2026 | 07_Evaluacion |
| REP-01 | Guía de Estructura y Evidencias del Repositorio | 1.1 | 08_Repositorio |

## Documentación técnica en el repositorio

| Tema | Ubicación |
|---|---|
| Decisiones de arquitectura (ADR) | [`docs/adr`](adr) |
| Catálogo de endpoints de la API | [`docs/api/README.md`](api/README.md) |
| Modelo de datos (Mermaid) | [`database/diagrams/modelo-datos.md`](../database/diagrams/modelo-datos.md) |
| Scripts de base de datos | [`database/scripts`](../database/scripts) |
| Evidencias del repositorio (EVR) | [`docs/evidence/README.md`](evidence/README.md) |
| Arranque rápido del sistema | [`docs/08-manual-tecnico/INICIO.md`](08-manual-tecnico/INICIO.md) |
| Historial de versiones | [`CHANGELOG.md`](../CHANGELOG.md) |

Las carpetas `docs/01-formulacion` a `docs/10-cierre-entrega` siguen la numeración de la suite documental
del programa; los documentos completos no se duplican aquí para no tener dos versiones que se desincronicen.
