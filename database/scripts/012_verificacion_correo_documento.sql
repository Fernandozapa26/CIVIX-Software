/*
CIVIX - 012 Verificación del correo y datos tributarios del usuario
Requisito de seguridad: quien se registra debe demostrar que el correo es suyo.
  - CorreoVerificado: las cuentas del registro público empiezan en 0 y no pueden iniciar sesión
    hasta escribir el código de 6 dígitos que se les envía. Las cuentas que ya existen y las que
    crea un Administrador quedan en 1.
  - CodigoVerificacionHash: resumen HMAC-SHA256 del código (el código nunca se guarda).
  - CodigoVerificacionExpira e IntentosVerificacion: el código vence a los 15 minutos y admite
    5 intentos.
Datos para cotizar y facturar (opcionales):
  - TipoDocumento (CC, NIT, CE, PAS), NumeroDocumento (el NIT con dígito de verificación) y Telefono.

Se ejecuta DESPUÉS de 011. Es seguro ejecutarlo más de una vez.
*/
USE [CIVIX];
GO

-- Necesario para el índice filtrado (sqlcmd los trae apagados por defecto).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.Usuarios', 'CorreoVerificado') IS NULL
    ALTER TABLE dbo.Usuarios ADD CorreoVerificado BIT NOT NULL
        CONSTRAINT DF_Usuarios_CorreoVerificado DEFAULT (1) WITH VALUES;
GO
IF COL_LENGTH('dbo.Usuarios', 'CodigoVerificacionHash') IS NULL
    ALTER TABLE dbo.Usuarios ADD CodigoVerificacionHash NVARCHAR(100) NULL;
GO
IF COL_LENGTH('dbo.Usuarios', 'CodigoVerificacionExpira') IS NULL
    ALTER TABLE dbo.Usuarios ADD CodigoVerificacionExpira DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Usuarios', 'IntentosVerificacion') IS NULL
    ALTER TABLE dbo.Usuarios ADD IntentosVerificacion INT NOT NULL
        CONSTRAINT DF_Usuarios_IntentosVerificacion DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Usuarios', 'TipoDocumento') IS NULL
    ALTER TABLE dbo.Usuarios ADD TipoDocumento NVARCHAR(5) NULL;
GO
IF COL_LENGTH('dbo.Usuarios', 'NumeroDocumento') IS NULL
    ALTER TABLE dbo.Usuarios ADD NumeroDocumento NVARCHAR(20) NULL;
GO
IF COL_LENGTH('dbo.Usuarios', 'Telefono') IS NULL
    ALTER TABLE dbo.Usuarios ADD Telefono NVARCHAR(20) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Usuarios_TipoDocumento')
    ALTER TABLE dbo.Usuarios WITH CHECK
        ADD CONSTRAINT CK_Usuarios_TipoDocumento CHECK (TipoDocumento IS NULL OR TipoDocumento IN (N'CC', N'NIT', N'CE', N'PAS'));
GO

/* Un mismo documento no puede pertenecer a dos usuarios. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Usuarios_Documento' AND object_id = OBJECT_ID('dbo.Usuarios'))
    CREATE UNIQUE INDEX UX_Usuarios_Documento ON dbo.Usuarios (TipoDocumento, NumeroDocumento)
        WHERE NumeroDocumento IS NOT NULL;
GO

/* Verificación */
SELECT
    SUM(CASE WHEN CorreoVerificado = 1 THEN 1 ELSE 0 END) AS CorreosVerificados,
    SUM(CASE WHEN CorreoVerificado = 0 THEN 1 ELSE 0 END) AS PendientesDeVerificar
FROM dbo.Usuarios;
GO
