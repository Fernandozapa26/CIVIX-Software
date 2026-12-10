/*
CIVIX - 014 Documento soporte con consecutivo automático
Requisito: cuando el proveedor no entrega factura, cuenta de cobro ni recibo (jornaleros, acarreos
informales), el gasto se respalda con un documento soporte que emite la constructora, con un
número consecutivo propio. Antes el usuario escribía cualquier número, sin control.
  - dbo.GastosObra.SoporteInterno: 1 si el número del soporte lo generó CIVIX (DS-AAAA-NNNN).
  - dbo.ConsecutivosDocumentoSoporte: último número usado por año. La API lo aumenta en la misma
    transacción en que guarda el gasto; un número nunca se vuelve a usar, ni siquiera si el gasto
    se elimina (la eliminación queda en la auditoría).
  - UX_GastosObra_SoporteInterno: impide que dos gastos tengan el mismo documento soporte.

Se ejecuta DESPUÉS de 013. Es seguro ejecutarlo más de una vez.
*/
USE [CIVIX];
GO

-- Necesario para el índice filtrado (sqlcmd los trae apagados por defecto).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.GastosObra', 'SoporteInterno') IS NULL
    ALTER TABLE dbo.GastosObra ADD SoporteInterno BIT NOT NULL
        CONSTRAINT DF_GastosObra_SoporteInterno DEFAULT (0) WITH VALUES;
GO

IF OBJECT_ID('dbo.ConsecutivosDocumentoSoporte', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConsecutivosDocumentoSoporte (
        Anio    INT NOT NULL CONSTRAINT PK_ConsecutivosDocumentoSoporte PRIMARY KEY,
        Ultimo  INT NOT NULL,
        CONSTRAINT CK_ConsecutivosDocumentoSoporte_Anio CHECK (Anio BETWEEN 2000 AND 2999),
        CONSTRAINT CK_ConsecutivosDocumentoSoporte_Ultimo CHECK (Ultimo >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_GastosObra_SoporteInterno' AND object_id = OBJECT_ID('dbo.GastosObra'))
    CREATE UNIQUE INDEX UX_GastosObra_SoporteInterno ON dbo.GastosObra (NumeroSoporte)
        WHERE SoporteInterno = 1;
GO

/* Verificación */
SELECT
    COL_LENGTH('dbo.GastosObra', 'SoporteInterno')       AS ColumnaSoporteInterno,
    OBJECT_ID('dbo.ConsecutivosDocumentoSoporte')        AS TablaConsecutivos,
    (SELECT COUNT(*) FROM dbo.GastosObra WHERE SoporteInterno = 1) AS DocumentosSoporte;
GO
