# Política de seguridad

## Versiones con soporte

| Versión | Soporte |
|---|---|
| 1.0.x | Sí |

## Cómo reportar una vulnerabilidad

No abras un issue público. Escribe a fzapaportillo@gmail.com con:

- Descripción del problema y módulo afectado.
- Pasos para reproducirlo.
- Impacto estimado.

El equipo confirmará la recepción en un plazo de cinco días hábiles, evaluará el reporte y,
si corresponde, publicará la corrección en una nueva versión registrada en el `CHANGELOG.md`.

## Controles aplicados en el proyecto

- Autenticación con JWT y autorización por roles en cada endpoint.
- Contraseñas almacenadas con hash; nunca en texto plano.
- Fotografías de avances fuera de la carpeta pública, entregadas solo a usuarios con acceso a la obra.
- Secretos fuera del repositorio: `appsettings.Development.json` y `.env` están en `.gitignore`;
  `.env.example` solo tiene valores ficticios.
- Auditoría de dependencias con `npm audit` y `dotnet list package --vulnerable` en el pipeline.
