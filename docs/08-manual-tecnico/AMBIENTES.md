# Ambientes de CIVIX

CIVIX 1.0.1 se ejecuta en local; no tiene un servidor productivo. Estos son los ambientes que existen y lo que
cambia en cada uno. El detalle de instalación está en [INICIO.md](INICIO.md) y en el Manual Técnico y de Operación.

| Ambiente | Dónde | `ASPNETCORE_ENVIRONMENT` | Base de datos | Frontend | Para qué |
|---|---|---|---|---|---|
| **Desarrollo** | Equipo de cada integrante | `Development` | LocalDB, cuenta de Windows | `npm start` (`ng serve`, puerto 4200) con `environment.ts` | Programar y probar a mano |
| **Integración continua** | GitHub Actions (`.github/workflows/ci.yml`) | — (no se ejecuta la API) | SQLite en memoria dentro de las pruebas | `npm run build` | Compilar, lint, pruebas y auditoría en cada PR |
| **Demostración** | Portátil de la sustentación u otro servidor | `Production` | SQL Server con el login `civix_app` | `npm run build` publicado con `config.js` | Mostrar la versión etiquetada |

## Diferencias de configuración

| Aspecto | Desarrollo | Demostración (`Production`) |
|---|---|---|
| Configuración de la API | `appsettings.Development.json` (ignorado por Git) | Variables de entorno (`.env.example` lista los nombres) |
| `Jwt:Key` | Opcional: si falta, se genera una clave temporal | Obligatoria (mínimo 32 caracteres); la API no arranca sin ella |
| OpenAPI (`/openapi/v1.json`) | Disponible | Desactivado |
| Errores no controlados | Página de excepción para desarrolladores | 500 con `{ mensaje, solicitud }`, sin traza interna |
| HTTPS | Sin redirección (el frontend llama a `http://localhost:5067`) | `UseHttpsRedirection` activo |
| Usuario de base de datos | Cuenta de Windows | `civix_app` con `db_datareader` y `db_datawriter` ([script](../../database/scripts/opcional/usuario_aplicacion.sql)) |
| URL de la API en el frontend | `environment.ts`: `http://localhost:5067/api` | `config.js` del sitio publicado; si está vacío, `/api` en el mismo dominio |
| CORS | `http://localhost:4200` | `Cors__OrigenesPermitidos__0` con el dominio del frontend |
| Datos | Cuentas de prueba del script 002 | Sin el script 002 (crear el administrador a mano) |

## Verificar un ambiente

- **Salud de la API:** `GET /health` responde `Healthy` si la API se conecta con la base de datos y
  `Unhealthy` (503) si no.
- **Logs:** la consola de la API escribe cada línea con fecha y hora (`yyyy-MM-dd HH:mm:ss`), nivel y categoría.

## Publicar el frontend en demostración

1. `npm run build` en `frontend/civix-front`.
2. Copiar `dist/civix-front/browser` al servidor web.
3. Editar `config.js` en el servidor: dejar `apiUrl` vacío si la API está en el mismo dominio bajo `/api`,
   o escribir la URL completa (`https://api.ejemplo.com/api`). No hace falta volver a compilar.
