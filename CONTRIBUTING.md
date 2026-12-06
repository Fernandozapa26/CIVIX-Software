# Convenciones de colaboración

## Ramas

- `main` es la rama de entrega y está protegida: no se hacen cambios directos.
- Cada integrante trabaja en su propia rama (`JuanGoez`, `JuanPaniagua`, `feature/fernando-zapa`) o en una
  rama por historia cuando el cambio es grande (por ejemplo `feature/obras-crud`).
- Antes de abrir un Pull Request se actualiza la rama con `main` (`git pull origin main`).

## Pull Requests

- Todo cambio entra a `main` por Pull Request con **una aprobación** de otro integrante.
- El pipeline de GitHub Actions (`.github/workflows/ci.yml`) debe pasar: compilación y pruebas del backend,
  linter, compilación y pruebas del frontend, y auditoría de dependencias.
- La descripción sigue la plantilla del repositorio: requisito (RF/RN), qué cambia, cómo probarlo y evidencia.

## Antes de subir cambios

| Parte | Comandos |
|---|---|
| Backend | `dotnet build` y `dotnet test` (en `backend/civix-backend.Tests`) |
| Frontend | `npm run lint`, `npm run build` y `npm test -- --watch=false` (en `frontend/civix-front`) |

## Commits

- Mensajes en español con prefijo: `feat`, `fix`, `docs`, `test`, `chore`, `ci`.
- Un commit por cambio coherente.

## Qué no se sube

- Secretos, contraseñas, tokens o cadenas de conexión reales (`appsettings.Development.json` y `.env` están en `.gitignore`).
- Bases de datos, fotos de `Almacenamiento/`, ni carpetas `bin/`, `obj/` o `node_modules/`.

## Versiones

- Versionado semántico; cada versión entregada se registra en `CHANGELOG.md` y se marca con una etiqueta `vX.Y.Z` sobre `main`.
