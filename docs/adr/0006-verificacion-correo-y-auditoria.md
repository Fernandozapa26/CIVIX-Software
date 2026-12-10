# ADR-0006 — Verificación del correo y auditoría de cambios

- **Estado:** Aceptado

## Contexto

Cualquier persona podía registrarse con un correo ajeno o inventado, y no había forma de saber quién cambió un
presupuesto, un gasto o un pago.

## Decisión

### Verificación del correo

- El registro público crea la cuenta sin verificar y envía un código de 6 dígitos al correo. Hasta escribirlo, el
  login responde 403 con `CORREO_NO_VERIFICADO` y la pantalla lleva a `/verificar-correo`.
- El código se genera con `RandomNumberGenerator`, vence a los 15 minutos, admite 5 intentos y solo se puede pedir
  uno nuevo cada 60 segundos. En la base solo se guarda su resumen HMAC-SHA256 con una clave derivada de `Jwt:Key`.
- Se rechazan correos sin dominio válido o de servicios desechables. Los endpoints tienen límite por IP.
- Las cuentas que crea un Administrador y las anteriores al script 012 quedan verificadas.
- Sin SMTP configurado, en desarrollo el código se escribe en la consola de la API.

### Auditoría

- `AuditoriaInterceptor` (EF Core `SaveChangesInterceptor`) escribe en `dbo.Auditoria` cada registro creado,
  modificado o eliminado, con usuario del token, fecha, IP y valores ("antes → después" al modificar). Ningún módulo
  tiene que acordarse de auditar.
- Nunca se escriben el hash de la contraseña ni el del código de verificación.
- Solo el Administrador la consulta (`GET /api/auditoria`), sin opción de editarla o borrarla desde la aplicación.

## Consecuencias

- Una cuenta pública no entra si el correo no es real y de la persona.
- Cada guardado hace una segunda escritura (la auditoría) dentro de la misma transacción de la solicitud.
- La auditoría crece con el uso: conviene definir una política de retención antes de un despliegue real.

## Trazabilidad

`database/scripts/012_verificacion_correo_documento.sql` · `database/scripts/013_auditoria.sql` ·
`VerificacionCorreoTests` · `AuditoriaInterceptorTests`
