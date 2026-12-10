/*
CIVIX - 011 Parámetros tributarios y liquidación con AIU e IVA en las cotizaciones
Requisito: la cotización debe liquidarse como en la construcción en Colombia:
  costo directo + Administración + Imprevistos + Utilidad (AIU) + IVA, con la retención
  en la fuente estimada.
  - dbo.ParametrosTributarios: una sola fila (Id = 1) con IVA, retención para contratos de
    construcción, UVT del año, base mínima de retención y AIU sugerido. Las tarifas cambian por
    ley o decreto: el Administrador las actualiza desde la aplicación.
  - dbo.Cotizaciones: tipo de contrato, porcentajes usados y valores liquidados.
    "Obra con AIU": el IVA se calcula sobre la utilidad (art. 3 del Decreto 1372 de 1992,
    compilado en el art. 1.3.1.7.9 del Decreto 1625 de 2016).
    "Suministro o servicio": el IVA se calcula sobre el valor total antes de IVA.
  - Al aprobar, el presupuesto de la obra es el presupuesto de costos
    (costo directo + administración + imprevistos); el total con IVA es el valor del contrato.

Las cotizaciones que ya existen quedan como "Obra con AIU" al 0 %: su costo directo es su total
y no cambia ningún valor. Verifica con un contador las tarifas antes de usarlas con clientes reales.

Se ejecuta DESPUÉS de 010. Es seguro ejecutarlo más de una vez.
Con sqlcmd, usa -f 65001 para que lea las tildes en UTF-8.
*/
USE [CIVIX];
GO

IF OBJECT_ID('dbo.ParametrosTributarios', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ParametrosTributarios (
        Id                              INT           NOT NULL CONSTRAINT PK_ParametrosTributarios PRIMARY KEY,
        PorcentajeIva                   DECIMAL(5,2)  NOT NULL,
        PorcentajeRetencionConstruccion DECIMAL(5,2)  NOT NULL,
        ValorUvt                        DECIMAL(18,2) NOT NULL,
        BaseMinimaRetencionUvt          DECIMAL(9,2)  NOT NULL,
        AdministracionPorDefecto        DECIMAL(5,2)  NOT NULL,
        ImprevistosPorDefecto           DECIMAL(5,2)  NOT NULL,
        UtilidadPorDefecto              DECIMAL(5,2)  NOT NULL,
        ValidezDiasPorDefecto           INT           NOT NULL,
        FechaActualizacion              DATETIME2(7)  NULL,
        ActualizadoPorUsuarioId         INT           NULL,
        CONSTRAINT CK_ParametrosTributarios_UnaFila CHECK (Id = 1),
        CONSTRAINT FK_ParametrosTributarios_Usuarios FOREIGN KEY (ActualizadoPorUsuarioId) REFERENCES dbo.Usuarios (Id)
    );
END
GO

/* Valores iniciales 2026: IVA general 19 %; retención en contratos de construcción 2 % desde 10 UVT;
   UVT 2026 = $52.374 (Resolución DIAN 000238). AIU sugerido 10 % / 5 % / 5 %. */
IF NOT EXISTS (SELECT 1 FROM dbo.ParametrosTributarios WHERE Id = 1)
    INSERT INTO dbo.ParametrosTributarios
        (Id, PorcentajeIva, PorcentajeRetencionConstruccion, ValorUvt, BaseMinimaRetencionUvt,
         AdministracionPorDefecto, ImprevistosPorDefecto, UtilidadPorDefecto, ValidezDiasPorDefecto, FechaActualizacion)
    VALUES (1, 19.00, 2.00, 52374.00, 10.00, 10.00, 5.00, 5.00, 30, SYSDATETIME());
GO

/* Columnas de la liquidación en dbo.Cotizaciones */
IF COL_LENGTH('dbo.Cotizaciones', 'TipoContrato') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD TipoContrato NVARCHAR(30) NOT NULL
        CONSTRAINT DF_Cotizaciones_TipoContrato DEFAULT (N'Obra con AIU') WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'PorcentajeAdministracion') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD PorcentajeAdministracion DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_PorcentajeAdministracion DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'PorcentajeImprevistos') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD PorcentajeImprevistos DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_PorcentajeImprevistos DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'PorcentajeUtilidad') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD PorcentajeUtilidad DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_PorcentajeUtilidad DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'PorcentajeIva') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD PorcentajeIva DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_PorcentajeIva DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'PorcentajeRetencion') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD PorcentajeRetencion DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_PorcentajeRetencion DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'CostoDirecto') IS NULL
BEGIN
    ALTER TABLE dbo.Cotizaciones ADD CostoDirecto DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_CostoDirecto DEFAULT (0) WITH VALUES;
END
GO
IF COL_LENGTH('dbo.Cotizaciones', 'ValorAdministracion') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD ValorAdministracion DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_ValorAdministracion DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'ValorImprevistos') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD ValorImprevistos DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_ValorImprevistos DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'ValorUtilidad') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD ValorUtilidad DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_ValorUtilidad DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'BaseIva') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD BaseIva DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_BaseIva DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'ValorIva') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD ValorIva DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_ValorIva DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'ValorRetencion') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD ValorRetencion DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Cotizaciones_ValorRetencion DEFAULT (0) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'ValidezDias') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD ValidezDias INT NOT NULL
        CONSTRAINT DF_Cotizaciones_ValidezDias DEFAULT (30) WITH VALUES;
GO
IF COL_LENGTH('dbo.Cotizaciones', 'FormaPago') IS NULL
    ALTER TABLE dbo.Cotizaciones ADD FormaPago NVARCHAR(250) NULL;
GO

/* Las cotizaciones anteriores no tenían AIU ni IVA: su costo directo es su total. */
UPDATE dbo.Cotizaciones
SET CostoDirecto = Total
WHERE CostoDirecto = 0 AND Total > 0
  AND ValorAdministracion = 0 AND ValorImprevistos = 0 AND ValorUtilidad = 0 AND ValorIva = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Cotizaciones_TipoContrato')
    ALTER TABLE dbo.Cotizaciones WITH CHECK
        ADD CONSTRAINT CK_Cotizaciones_TipoContrato CHECK (TipoContrato IN (N'Obra con AIU', N'Suministro o servicio'));
GO

/* Verificación */
SELECT PorcentajeIva, PorcentajeRetencionConstruccion, ValorUvt, BaseMinimaRetencionUvt,
       AdministracionPorDefecto, ImprevistosPorDefecto, UtilidadPorDefecto
FROM dbo.ParametrosTributarios;

SELECT Numero, TipoContrato, CostoDirecto, ValorIva, Total FROM dbo.Cotizaciones ORDER BY Id;
GO
