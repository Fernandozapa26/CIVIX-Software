# Índice de evidencias — CIVIX v1.0.1

Cada evidencia se relaciona con el requisito o la entrega y con el Pull Request (PR) que la contiene.
Los PR conservan el código revisado, la aprobación de otro integrante y la fecha de integración a `main`.

| ID | Elemento trazado | Tipo de evidencia | Ubicación | Versión | Responsable |
|---|---|---|---|---|---|
| EV-001 | Autenticación, registro y roles | Código revisado y prueba manual por rol | PR #4 | 1.0.0 | Juan David Londoño Goez |
| EV-002 | RF-006 y RF-007 Materiales por obra, estados y retiros | Código revisado y prueba manual | PR #1, PR #5 | 1.0.0 | Fernando José Zapa Portillo |
| EV-003 | Obras y Avances con fotografías | Código revisado y prueba manual | PR #6 | 1.0.0 | Juan Daniel Paniagua Tapias |
| EV-004 | RF-008 a RF-010 Cotizaciones, PDF y aprobación | Código revisado, PDF generado y obra creada | PR #7, PR #14 | 1.0.0 | Fernando José Zapa Portillo |
| EV-005 | Panel de inicio por rol | Código revisado y prueba manual | PR #8 | 1.0.0 | Fernando José Zapa Portillo |
| EV-006 | Administración de usuarios | Código revisado y prueba manual | PR #9 | 1.0.0 | Juan David Londoño Goez |
| EV-007 | Fotografías protegidas | Código revisado; acceso denegado sin permiso | PR #10 | 1.0.0 | Juan Daniel Paniagua Tapias |
| EV-008 | Recuperación de contraseña | Código revisado y enlace de 30 minutos | PR #11 | 1.0.0 | Juan David Londoño Goez |
| EV-009 | Corrección de hallazgos de pruebas | Código revisado | PR #13, #15, #16 | 1.0.0 | Los tres integrantes |
| EV-010 | Seguridad de dependencias | `npm audit` y `dotnet list package --vulnerable` | PR #13, #18, #20, #21 | 1.0.0 | Juan David Londoño Goez |
| EV-011 | Pruebas automatizadas del frontend y del backend | Vitest y 34 pruebas xUnit con SQLite en memoria, ejecutadas en el pipeline | `frontend/civix-front/src/**/*.spec.ts` · `backend/civix-backend.Tests` (PR #24) | 1.0.1 | Los tres integrantes |
| EV-012 | Integración continua | Pipeline de GitHub Actions | `.github/workflows/ci.yml` | 1.0.1 | Fernando José Zapa Portillo |
| EV-013 | Contrato de la API | Catálogo de endpoints y errores | `docs/api/README.md` | 1.0.1 | Juan David Londoño Goez |
| EV-014 | Modelo de datos | Diagrama fuente en Mermaid | `database/diagrams/modelo-datos.md` | 1.0.1 | Juan David Londoño Goez |
| EV-015 | Hallazgo ACC-001 de accesibilidad | Contraste AA (4,5:1) del texto secundario | PR #22 | 1.0.1 | Juan Daniel Paniagua Tapias |
