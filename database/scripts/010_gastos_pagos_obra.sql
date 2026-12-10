/*
CIVIX - 010 Gastos de obra y pagos del cliente (control financiero completo)
Requisito: hasta ahora solo los materiales consumían el presupuesto de la obra. Este script agrega:
  - dbo.GastosObra: mano de obra, equipos, transporte, subcontratos y otros gastos, cada uno con
    su soporte (número de factura, cuenta de cobro o recibo), proveedor, valor antes de IVA, IVA y total.
    Opcionalmente, el archivo de la factura (PDF o imagen) guardado por la API.
  - dbo.PagosObra: anticipo, abonos y pago final del cliente, con medio de pago y referencia.
La API calcula: ejecutado = materiales + gastos; saldo = presupuesto − ejecutado;
cartera = valor del contrato − pagos; y compara el % ejecutado con el avance físico de la obra.

Se ejecuta DESPUÉS de 009. Es seguro ejecutarlo más de una vez.
Con sqlcmd, usa -f 65001 para que lea las tildes en UTF-8 (la "ó" del CHECK se escribe con NCHAR(243)
para que funcione igual aunque se olvide ese parámetro).
*/
USE [CIVIX];
GO

IF OBJECT_ID('dbo.GastosObra', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GastosObra (
        Id                     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GastosObra PRIMARY KEY,
        ObraId                 INT            NOT NULL,
        Categoria              NVARCHAR(30)   NOT NULL,
        Concepto               NVARCHAR(250)  NOT NULL,
        ProveedorNombre        NVARCHAR(150)  NOT NULL,
        ProveedorDocumento     NVARCHAR(20)   NULL,
        NumeroSoporte          NVARCHAR(50)   NOT NULL,
        FechaGasto             DATE           NOT NULL,
        ValorBase              DECIMAL(18,2)  NOT NULL,
        ValorIva               DECIMAL(18,2)  NOT NULL CONSTRAINT DF_GastosObra_ValorIva DEFAULT (0),
        ValorTotal             DECIMAL(18,2)  NOT NULL,
        Observacion            NVARCHAR(500)  NULL,
        ArchivoSoporte         NVARCHAR(60)   NULL,
        FechaRegistro          DATETIME2(7)   NOT NULL CONSTRAINT DF_GastosObra_FechaRegistro DEFAULT (SYSDATETIME()),
        RegistradoPorUsuarioId INT            NOT NULL,
        CONSTRAINT FK_GastosObra_Obras FOREIGN KEY (ObraId) REFERENCES dbo.Obras (Id),
        CONSTRAINT FK_GastosObra_Usuarios FOREIGN KEY (RegistradoPorUsuarioId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT CK_GastosObra_Categoria CHECK (Categoria IN (N'Mano de obra', N'Equipos', N'Transporte', N'Subcontratos', N'Otros')),
        CONSTRAINT CK_GastosObra_ValorBase CHECK (ValorBase > 0),
        CONSTRAINT CK_GastosObra_ValorIva CHECK (ValorIva >= 0 AND ValorIva <= ValorBase),
        CONSTRAINT CK_GastosObra_ValorTotal CHECK (ValorTotal = ValorBase + ValorIva)
    );

    CREATE INDEX IX_GastosObra_ObraId ON dbo.GastosObra (ObraId);
END
GO

IF OBJECT_ID('dbo.PagosObra', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PagosObra (
        Id                     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PagosObra PRIMARY KEY,
        ObraId                 INT            NOT NULL,
        Tipo                   NVARCHAR(20)   NOT NULL,
        Valor                  DECIMAL(18,2)  NOT NULL,
        FechaPago              DATE           NOT NULL,
        MedioPago              NVARCHAR(20)   NOT NULL,
        Referencia             NVARCHAR(100)  NULL,
        Observacion            NVARCHAR(500)  NULL,
        FechaRegistro          DATETIME2(7)   NOT NULL CONSTRAINT DF_PagosObra_FechaRegistro DEFAULT (SYSDATETIME()),
        RegistradoPorUsuarioId INT            NOT NULL,
        CONSTRAINT FK_PagosObra_Obras FOREIGN KEY (ObraId) REFERENCES dbo.Obras (Id),
        CONSTRAINT FK_PagosObra_Usuarios FOREIGN KEY (RegistradoPorUsuarioId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT CK_PagosObra_Tipo CHECK (Tipo IN (N'Anticipo', N'Abono', N'Pago final')),
        CONSTRAINT CK_PagosObra_MedioPago CHECK (MedioPago IN (N'Transferencia', N'Consignaci' + NCHAR(243) + N'n', N'Efectivo', N'Cheque')),
        CONSTRAINT CK_PagosObra_Valor CHECK (Valor > 0)
    );

    CREATE INDEX IX_PagosObra_ObraId ON dbo.PagosObra (ObraId);
END
GO

/* Verificación */
SELECT
    (SELECT COUNT(*) FROM dbo.GastosObra) AS GastosRegistrados,
    (SELECT COUNT(*) FROM dbo.PagosObra)  AS PagosRegistrados;
GO
