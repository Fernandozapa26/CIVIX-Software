# ADR-0001 — Decisiones técnicas iniciales

- **Estado:** Aceptado (actualizado el 2026-12-04 con las decisiones confirmadas en la versión 1.0.0)

## Contexto

El equipo de tres integrantes debía construir en un semestre una aplicación web para gestionar obras
de construcción, con roles diferenciados y sin costos de licencias.

## Opciones consideradas

- Monolito con vistas del servidor (ASP.NET MVC).
- SPA en Angular + API REST en ASP.NET Core + SQL Server.

## Decisión

| Tema | Decisión |
|---|---|
| Frontend | Angular 21 (componentes standalone y signals), TypeScript 5.9, Bootstrap 5.3 |
| Backend | ASP.NET Core Web API sobre .NET 10 |
| Datos | SQL Server con Entity Framework Core 10 para el acceso a datos |
| Esquema | Scripts SQL numerados en `database/scripts` (001 a 006) en lugar de migraciones de EF Core |
| Autenticación | JWT emitido por la propia API; contraseñas con `PasswordHasher` de ASP.NET Core |
| Roles | Administrador, Ingeniero y Cliente; el acceso a cada obra se controla con la tabla `ObraUsuarios` |
| Cotizaciones | Total recalculado en el servidor, PDF generado en el navegador con jsPDF, anulación con borrado lógico |
| Avance de obra | Se calcula automáticamente con el avance más reciente registrado |
| Repositorio | Monorepositorio en GitHub; integración a `main` solo por Pull Request con una aprobación |
| Despliegue | Ejecución local (API en el puerto 5067, frontend en el 4200); sin hosting productivo en la v1.0 |

## Consecuencias

- El frontend y el backend se desarrollan y prueban por separado y se comunican por contratos REST.
- Los scripts SQL deben ejecutarse en orden; cada cambio de esquema exige un script nuevo.
- Las herramientas usadas son gratuitas.

## Trazabilidad

RF de autenticación, obras, materiales (RF-006, RF-007), cotizaciones (RF-008 a RF-010) y avances.
