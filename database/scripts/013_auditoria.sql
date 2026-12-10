/*
CIVIX - 013 Auditoría de cambios
Requisito de seguridad y trazabilidad: saber quién creó, modificó o eliminó cada registro y cuándo.
  - dbo.Auditoria: una fila por cada registro creado, modificado o eliminado desde la aplicación,
    con el usuario del token, la fecha, la IP y los valores (al modificar, "antes → después").
  - La escribe automáticamente la API (Data/AuditoriaInterceptor.cs); no se edita ni se borra
    desde la aplicación. El hash de la contraseña y del código de verificación nunca se escriben.
  - Solo el Administrador la consulta (Configuración > Auditoría).

Se ejecuta DESPUÉS de 012. Es seguro ejecutarlo más de una vez.
*/
USE [CIVIX];
GO

IF OBJECT_ID('dbo.Auditoria', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Auditoria (
        Id            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Auditoria PRIMARY KEY,
        Fecha         DATETIME2(7)    NOT NULL,
        UsuarioId     INT             NULL,
        UsuarioNombre NVARCHAR(150)   NULL,
        Accion        NVARCHAR(10)    NOT NULL,
        Entidad       NVARCHAR(60)    NOT NULL,
        EntidadId     NVARCHAR(40)    NULL,
        Detalle       NVARCHAR(4000)  NULL,
        DireccionIp   NVARCHAR(45)    NULL,
        CONSTRAINT CK_Auditoria_Accion CHECK (Accion IN (N'Crear', N'Modificar', N'Eliminar'))
    );

    CREATE INDEX IX_Auditoria_Fecha ON dbo.Auditoria (Fecha);
    CREATE INDEX IX_Auditoria_Entidad ON dbo.Auditoria (Entidad, EntidadId);
END
GO

/* Verificación */
SELECT COUNT(*) AS RegistrosDeAuditoria FROM dbo.Auditoria;
GO
