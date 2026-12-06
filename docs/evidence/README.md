# Índice de evidencias — CIVIX v1.0.1

Cada evidencia del repositorio (EVR) se relaciona con el requisito o la entrega y con el Pull Request (PR) que la contiene.
Los PR conservan el código revisado, la aprobación de otro integrante y la fecha de integración a `main`.

Las capturas de los casos de prueba CP-001 a CP-024 se llaman **EV-001 a EV-024** y están en el
Plan de Calidad, Pruebas y Aceptación v2.2 (carpeta `04_Calidad` del Drive). Los códigos **EVR** de esta
tabla son las evidencias que viven en el repositorio.

| ID | Elemento trazado | Tipo de evidencia | Ubicación | Versión | Responsable |
|---|---|---|---|---|---|
| EVR-001 | Autenticación, registro y roles | Código revisado y prueba manual por rol | PR #4 | 1.0.0 | Juan David Londoño Goez |
| EVR-002 | RF-006 y RF-007 Materiales por obra, estados y retiros | Código revisado y prueba manual | PR #1, PR #5 | 1.0.0 | Fernando José Zapa Portillo |
| EVR-003 | Obras y Avances con fotografías | Código revisado y prueba manual | PR #6 | 1.0.0 | Juan Daniel Paniagua Tapias |
| EVR-004 | RF-008 a RF-010 Cotizaciones, PDF y aprobación | Código revisado, PDF generado y obra creada | PR #7, PR #14 | 1.0.0 | Fernando José Zapa Portillo |
| EVR-005 | Panel de inicio por rol | Código revisado y prueba manual | PR #8 | 1.0.0 | Fernando José Zapa Portillo |
| EVR-006 | Administración de usuarios | Código revisado y prueba manual | PR #9 | 1.0.0 | Juan David Londoño Goez |
| EVR-007 | Fotografías protegidas | Código revisado; acceso denegado sin permiso | PR #10 | 1.0.0 | Juan Daniel Paniagua Tapias |
| EVR-008 | Recuperación de contraseña | Código revisado y enlace de 30 minutos | PR #11 | 1.0.0 | Juan David Londoño Goez |
| EVR-009 | Corrección de hallazgos de pruebas | Código revisado | PR #13, #15, #16 | 1.0.0 | Los tres integrantes |
| EVR-010 | Seguridad de dependencias | `npm audit` y `dotnet list package --vulnerable` | PR #13, #18, #20, #21 | 1.0.0 | Juan David Londoño Goez |
| EVR-011 | Pruebas automatizadas del frontend y del backend | Vitest y 36 pruebas xUnit con SQLite en memoria, ejecutadas en el pipeline | `frontend/civix-front/src/**/*.spec.ts` · `backend/civix-backend.Tests` (PR #24) | 1.0.1 | Los tres integrantes |
| EVR-012 | Integración continua | Pipeline de GitHub Actions | `.github/workflows/ci.yml` | 1.0.1 | Fernando José Zapa Portillo |
| EVR-013 | Contrato de la API | Catálogo de endpoints y errores | `docs/api/README.md` | 1.0.1 | Juan David Londoño Goez |
| EVR-014 | Modelo de datos | Diagrama fuente en Mermaid | `database/diagrams/modelo-datos.md` | 1.0.1 | Juan David Londoño Goez |
| EVR-015 | Hallazgo ACC-001 de accesibilidad | Contraste AA (4,5:1) del texto secundario | PR #22 | 1.0.1 | Juan Daniel Paniagua Tapias |
| EVR-016 | Linter del frontend | ESLint con angular-eslint 21 y reglas de accesibilidad, ejecutado en el pipeline | `frontend/civix-front/eslint.config.js` (PR #26) | 1.0.1 | Juan David Londoño Goez |
| EVR-017 | RNF-008 rendimiento | 8 consultas principales medidas 10 veces; máximo 96,7 ms frente al umbral de 2 s (05/12/2026) | `docs/evidence/resultados/RNF-008_resumen_20261205_2039.md` (PR #28) | 1.0.1 | Juan David Londoño Goez |
| EVR-018 | DAT-06 respaldo y restauración | Respaldo con CHECKSUM, RESTORE VERIFYONLY y restauración en una base aparte: 11 de 11 tablas coinciden (05/12/2026) | `docs/evidence/resultados/DAT-06_restauracion_20261205_2038.md` (PR #28) | 1.0.1 | Juan David Londoño Goez |
