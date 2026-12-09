/*
CIVIX - 007 Precios de materiales y control del presupuesto de la obra
Requisito: control financiero de materiales.
  - Cada material del catálogo tiene un precio unitario de referencia.
  - Cada material registrado en una obra guarda el precio unitario de esa compra
    (se sugiere el del catálogo y se puede cambiar). Su costo es Cantidad x PrecioUnitario.
  - El costo de todos los materiales registrados en la obra se resta del presupuesto de la obra
    (el total de la cotización aprobada que creó la obra). La API calcula lo ejecutado y el saldo;
    el presupuesto original no se modifica.

Se ejecuta DESPUÉS de 006. Es seguro ejecutarlo más de una vez.
Los registros que ya existían quedan con precio 0 hasta que se les asigne uno.
*/
USE [CIVIX];
GO

/* 1. Precio de referencia en el catálogo */
IF COL_LENGTH('dbo.Materiales', 'PrecioUnitario') IS NULL
    ALTER TABLE dbo.Materiales ADD PrecioUnitario DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Materiales_PrecioUnitario DEFAULT (0) WITH VALUES;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Materiales_PrecioUnitario')
    ALTER TABLE dbo.Materiales WITH CHECK
        ADD CONSTRAINT CK_Materiales_PrecioUnitario CHECK (PrecioUnitario >= 0);
GO

/* 2. Precio de cada material registrado en una obra */
IF COL_LENGTH('dbo.ObraMateriales', 'PrecioUnitario') IS NULL
    ALTER TABLE dbo.ObraMateriales ADD PrecioUnitario DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_ObraMateriales_PrecioUnitario DEFAULT (0) WITH VALUES;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_ObraMateriales_PrecioUnitario')
    ALTER TABLE dbo.ObraMateriales WITH CHECK
        ADD CONSTRAINT CK_ObraMateriales_PrecioUnitario CHECK (PrecioUnitario >= 0);
GO

/* 3. Verificación */
SELECT
    (SELECT COUNT(*) FROM dbo.Materiales)     AS MaterialesEnCatalogo,
    (SELECT COUNT(*) FROM dbo.ObraMateriales) AS MaterialesRegistradosEnObras;
GO
