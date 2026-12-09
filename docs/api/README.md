# API REST de CIVIX — v1

- **URL base (desarrollo):** `http://localhost:5067`
- **Contrato OpenAPI:** la API publica su especificación en `GET /openapi/v1.json` cuando se ejecuta en
  ambiente Development (paquete `Microsoft.AspNetCore.OpenApi`).
- **Autenticación:** encabezado `Authorization: Bearer <token>` con el JWT que devuelve `POST /api/auth/login`.
- **Roles:** *Todos* = Administrador, Ingeniero y Cliente · *Gestión* = Administrador e Ingeniero.
  Además del rol, el acceso a cada obra se valida con la tabla `ObraUsuarios`.

## Endpoints

| Módulo | Método y ruta | Roles | Descripción |
|---|---|---|---|
| Autenticación | `POST /api/auth/login` | Público | Inicia sesión y devuelve el JWT |
| Autenticación | `POST /api/auth/register` | Público | Registra un usuario con rol Cliente |
| Autenticación | `GET /api/auth/me` | Autenticado | Datos del usuario actual |
| Autenticación | `POST /api/auth/olvide-password` | Público | Envía el enlace de recuperación (30 minutos) |
| Autenticación | `POST /api/auth/validar-token-recuperacion` | Público | Verifica que el enlace siga vigente |
| Autenticación | `POST /api/auth/restablecer-password` | Público | Guarda la nueva contraseña |
| Usuarios | `GET /api/usuarios` | Administrador | Lista usuarios |
| Usuarios | `PUT /api/usuarios/{id}` | Administrador | Edita datos y rol |
| Usuarios | `DELETE /api/usuarios/{id}` | Administrador | Desactiva el usuario (no lo borra) |
| Usuarios | `POST /api/usuarios/{id}/reactivar` | Administrador | Reactiva el usuario |
| Obras | `GET /api/obras` · `GET /api/obras/{id}` | Todos | Obras activas a las que el usuario tiene acceso; con `?archivadas=true`, las archivadas |
| Obras | `POST /api/obras` · `PUT /api/obras/{id}` | Gestión | Crea o edita una obra |
| Obras | `POST /api/obras/{id}/archivar` · `POST /api/obras/{id}/restaurar` | Gestión | Pasa la obra a Obras archivadas (conserva su historial) o la devuelve a la lista |
| Obras | `DELETE /api/obras/{id}` | Gestión | Eliminación definitiva: solo obras archivadas y sin avances, materiales, cotizaciones ni retiros recibidos |
| Avances | `GET /api/avances` · `GET /api/avances/{id}` | Todos | Avances de las obras con acceso |
| Avances | `POST /api/avances` · `PUT /api/avances/{id}` · `DELETE /api/avances/{id}` | Gestión | Registra, edita o elimina un avance |
| Avances | `POST /api/avances/imagenes` | Gestión | Sube fotografías (JPG, PNG, GIF o WEBP; máx. 5 MB) |
| Avances | `GET /api/avances/imagenes/{nombre}` | Todos | Entrega una foto solo si el usuario tiene acceso a la obra |
| Materiales | `GET /api/materiales` · `GET /api/materiales/{id}` | Todos | Catálogo de materiales |
| Materiales | `POST /api/materiales` · `PUT /api/materiales/{id}` · `DELETE /api/materiales/{id}` | Gestión | Administra el catálogo (borrado lógico) |
| Materiales por obra | `GET` y `POST /api/obras/{obraId}/materiales` | Gestión | Materiales de una obra con precio unitario y costo; al registrar, si no se envía precio se usa el del catálogo y la respuesta trae `advertenciaPresupuesto` si se supera el presupuesto |
| Materiales por obra | `PUT` y `DELETE /api/obras/{obraId}/materiales/{id}` | Gestión | Cambia cantidad, precio o estado (Pedido, En bodega, Retirado), o elimina |
| Materiales por obra | `GET /api/obras/{obraId}/materiales/resumen-financiero` | Gestión | Presupuesto de la obra, costo ejecutado en materiales y saldo |
| Retiros | `GET /api/retiros-material?obraId={id}` | Gestión | Historial de retiros de la obra |
| Retiros | `POST /api/retiros-material` | Gestión | Registra un retiro parcial o total con quién retira y obra de destino |
| Cotizaciones | `GET /api/cotizaciones` · `GET /api/cotizaciones/{id}` | Gestión | El Ingeniero solo ve sus cotizaciones |
| Cotizaciones | `POST /api/cotizaciones` · `PUT /api/cotizaciones/{id}` | Gestión | Crea o edita; el total se recalcula en el servidor |
| Cotizaciones | `DELETE /api/cotizaciones/{id}` | Gestión | Anula la cotización (borrado lógico) |
| Cotizaciones | `POST /api/cotizaciones/{id}/aprobar` | Administrador | Aprueba y crea la obra |
| Cotizaciones | `POST /api/cotizaciones/{id}/rechazar` | Administrador | Rechaza la cotización |
| Catálogos | `GET /api/catalogos/usuarios` · `/obras` · `/cotizaciones` | Gestión | Listas para los formularios |
| Inicio | `GET /api/inicio` | Todos | Resumen e indicadores según el rol |

## Errores

Las respuestas de error devuelven `{ "mensaje": "..." }` con el código HTTP correspondiente:

| Código | Significado | Acción del cliente |
|---|---|---|
| 400 | Datos inválidos o regla de negocio incumplida | Corregir los datos indicados en el mensaje |
| 401 | Sin token o token vencido | Iniciar sesión de nuevo |
| 403 | El rol o el acceso a la obra no lo permite | No reintentar |
| 404 | El recurso no existe o fue anulado | Actualizar la lista |
| 409 | Conflicto, por ejemplo un correo ya registrado | Usar otro valor |

## Versionamiento

La API está en su versión 1 y no lleva prefijo de versión en la ruta. Un cambio incompatible exigirá
publicar `/api/v2` y registrarlo en el `CHANGELOG.md`.
