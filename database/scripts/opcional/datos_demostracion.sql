/*
CIVIX - Datos de demostración para la sustentación (OPCIONAL)
Crea una obra realista con todo el ciclo financiero, para mostrar la aplicación con datos creíbles:
  - Cotización COT-AAAA-NNNN "Casa campestre Rionegro" liquidada con AIU (10 % / 5 % / 5 %) e IVA del 19 %
    sobre la utilidad, aprobada.
  - Obra en ejecución con presupuesto de costos de $86.250.000 y valor del contrato de $90.712.500.
  - Materiales con precio, gastos de mano de obra, equipos, transporte y subcontratos con su factura,
    dos avances (35 %) y los pagos del cliente (anticipo y un abono).
Usa los primeros usuarios con rol Administrador, Ingeniero y Cliente que existan (los del script 002).

Requiere los scripts 001 a 013. Si la obra "Casa campestre Rionegro" ya existe, no hace nada.
Ejecútalo con -f 65001 para que las tildes se guarden bien:
  sqlcmd -S localhost -E -C -d CIVIX -f 65001 -i database/scripts/opcional/datos_demostracion.sql
*/
USE [CIVIX];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (SELECT 1 FROM dbo.Obras WHERE Nombre = N'Casa campestre Rionegro')
BEGIN
    PRINT 'La obra de demostración ya existe: no se hizo ningún cambio.';
    RETURN;
END

DECLARE @admin INT = (SELECT TOP 1 ur.UsuarioId FROM dbo.UsuariosRoles ur WHERE ur.RolId = 1 ORDER BY ur.UsuarioId);
DECLARE @ing   INT = (SELECT TOP 1 ur.UsuarioId FROM dbo.UsuariosRoles ur WHERE ur.RolId = 2 ORDER BY ur.UsuarioId);
DECLARE @cli   INT = (SELECT TOP 1 ur.UsuarioId FROM dbo.UsuariosRoles ur WHERE ur.RolId = 3 ORDER BY ur.UsuarioId);

IF @admin IS NULL OR @ing IS NULL OR @cli IS NULL
BEGIN
    PRINT 'Faltan usuarios con rol Administrador, Ingeniero o Cliente. Ejecuta primero el script 002.';
    RETURN;
END

DECLARE @hoy DATE = CAST(GETDATE() AS DATE);
DECLARE @clienteNombre NVARCHAR(150) = (SELECT Nombre FROM dbo.Usuarios WHERE Id = @cli);

BEGIN TRANSACTION;

/* Datos tributarios del cliente (solo si no los tiene) */
UPDATE dbo.Usuarios
SET TipoDocumento = N'CC', NumeroDocumento = N'1037654321', Telefono = N'300 456 7890'
WHERE Id = @cli AND NumeroDocumento IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE TipoDocumento = N'CC' AND NumeroDocumento = N'1037654321');

/* Cotización con AIU */
DECLARE @consecutivo INT = (
    SELECT ISNULL(MAX(TRY_CAST(RIGHT(Numero, 4) AS INT)), 0) + 1
    FROM dbo.Cotizaciones
    WHERE Numero LIKE N'COT-' + CAST(YEAR(@hoy) AS NVARCHAR(4)) + N'-%');
DECLARE @numero NVARCHAR(30) = N'COT-' + CAST(YEAR(@hoy) AS NVARCHAR(4)) + N'-' + RIGHT(N'0000' + CAST(@consecutivo AS NVARCHAR(10)), 4);

INSERT INTO dbo.Cotizaciones
    (Numero, Fecha, CreadoPorUsuarioId, ClienteId, NombreProyecto, Descripcion, Ubicacion, Estado, Total, Activo,
     FechaDecision, DecididaPorUsuarioId, TipoContrato,
     PorcentajeAdministracion, PorcentajeImprevistos, PorcentajeUtilidad, PorcentajeIva, PorcentajeRetencion,
     CostoDirecto, ValorAdministracion, ValorImprevistos, ValorUtilidad, BaseIva, ValorIva, ValorRetencion,
     ValidezDias, FormaPago)
VALUES
    (@numero, DATEADD(DAY, -75, @hoy), @ing, @cli, N'Casa campestre Rionegro',
     N'Construcción de vivienda campestre de un piso, 120 m², con cubierta en madera inmunizada.',
     N'Rionegro, Antioquia', N'Aprobada', 90712500.00, 1,
     DATEADD(DAY, -70, @hoy), @admin, N'Obra con AIU',
     10.00, 5.00, 5.00, 19.00, 2.00,
     75000000.00, 7500000.00, 3750000.00, 3750000.00, 3750000.00, 712500.00, 1800000.00,
     30, N'30 % de anticipo y el saldo por cortes de obra quincenales');

DECLARE @cotizacionId INT = SCOPE_IDENTITY();

INSERT INTO dbo.CotizacionDetalles (CotizacionId, Concepto, Cantidad, PrecioUnitario) VALUES
    (@cotizacionId, N'Preliminares: localización, replanteo y descapote', 1, 4500000.00),
    (@cotizacionId, N'Cimentación en concreto de 3.000 psi (m³)', 18, 650000.00),
    (@cotizacionId, N'Mampostería en bloque de concreto (m²)', 220, 85000.00),
    (@cotizacionId, N'Estructura de cubierta en madera inmunizada', 1, 22000000.00),
    (@cotizacionId, N'Instalaciones hidrosanitarias', 1, 9800000.00),
    (@cotizacionId, N'Instalaciones eléctricas', 1, 8300000.00);

/* Obra creada al aprobar: presupuesto de costos = costo directo + administración + imprevistos */
INSERT INTO dbo.Obras
    (Nombre, Descripcion, Cliente, Ubicacion, FechaInicio, FechaFinEstimada, Estado, Presupuesto, Avance, Personal, FechaCreacion, Archivada)
VALUES
    (N'Casa campestre Rionegro',
     N'Construcción de vivienda campestre de un piso, 120 m², con cubierta en madera inmunizada.',
     @clienteNombre, N'Rionegro, Antioquia', DATEADD(DAY, -60, @hoy), DATEADD(DAY, 120, @hoy),
     N'En ejecución', 86250000.00, 35, 8, DATEADD(DAY, -70, @hoy), 0);

DECLARE @obraId INT = SCOPE_IDENTITY();

UPDATE dbo.Cotizaciones SET ObraId = @obraId WHERE Id = @cotizacionId;

INSERT INTO dbo.ObraUsuarios (ObraId, UsuarioId, FechaAsignacion, Activo) VALUES
    (@obraId, @cli, DATEADD(DAY, -70, @hoy), 1),
    (@obraId, @ing, DATEADD(DAY, -70, @hoy), 1);

/* Materiales del catálogo (se crean si no existen) */
IF NOT EXISTS (SELECT 1 FROM dbo.Materiales WHERE Nombre = N'Cemento gris de uso general 50 kg')
    INSERT INTO dbo.Materiales (Nombre, UnidadMedida, Descripcion, Activo, PrecioUnitario)
    VALUES (N'Cemento gris de uso general 50 kg', N'bulto', N'Cemento portland tipo UG', 1, 32500.00);
IF NOT EXISTS (SELECT 1 FROM dbo.Materiales WHERE Nombre = N'Bloque de concreto 12x20x40')
    INSERT INTO dbo.Materiales (Nombre, UnidadMedida, Descripcion, Activo, PrecioUnitario)
    VALUES (N'Bloque de concreto 12x20x40', N'unidad', NULL, 1, 2900.00);
IF NOT EXISTS (SELECT 1 FROM dbo.Materiales WHERE Nombre = N'Arena de río lavada')
    INSERT INTO dbo.Materiales (Nombre, UnidadMedida, Descripcion, Activo, PrecioUnitario)
    VALUES (N'Arena de río lavada', N'm³', NULL, 1, 95000.00);
IF NOT EXISTS (SELECT 1 FROM dbo.Materiales WHERE Nombre = N'Varilla corrugada 1/2" x 6 m')
    INSERT INTO dbo.Materiales (Nombre, UnidadMedida, Descripcion, Activo, PrecioUnitario)
    VALUES (N'Varilla corrugada 1/2" x 6 m', N'unidad', N'Acero de refuerzo 60.000 psi', 1, 38000.00);

INSERT INTO dbo.ObraMateriales (ObraId, MaterialId, Cantidad, FechaRegistro, RegistradoPorUsuarioId, Estado, CotizacionId, PrecioUnitario)
SELECT @obraId, m.Id, v.Cantidad, DATEADD(DAY, v.Dias, CAST(@hoy AS DATETIME2)), @ing, v.Estado, @cotizacionId, v.Precio
FROM (VALUES
        (N'Cemento gris de uso general 50 kg', 180.000, 32500.00, N'En bodega', -55),
        (N'Arena de río lavada',                 24.000, 95000.00, N'En bodega', -55),
        (N'Varilla corrugada 1/2" x 6 m',       160.000, 38000.00, N'En bodega', -50),
        (N'Bloque de concreto 12x20x40',       2600.000,  2900.00, N'Pedido',    -10)
     ) AS v (Nombre, Cantidad, Precio, Estado, Dias)
JOIN dbo.Materiales m ON m.Nombre = v.Nombre;

/* Gastos con su soporte (no materiales) */
INSERT INTO dbo.GastosObra
    (ObraId, Categoria, Concepto, ProveedorNombre, ProveedorDocumento, NumeroSoporte, FechaGasto,
     ValorBase, ValorIva, ValorTotal, Observacion, FechaRegistro, RegistradoPorUsuarioId)
VALUES
    (@obraId, N'Mano de obra', N'Cuadrilla de cimentación, quincena 1', N'Obras y Montajes Restrepo S.A.S.', N'901234567-7', N'CC-0142',
     DATEADD(DAY, -45, @hoy), 6800000.00, 0.00, 6800000.00, N'Cuenta de cobro; régimen no responsable de IVA', DATEADD(DAY, -45, @hoy), @ing),
    (@obraId, N'Mano de obra', N'Cuadrilla de mampostería, quincena 2', N'Obras y Montajes Restrepo S.A.S.', N'901234567-7', N'CC-0157',
     DATEADD(DAY, -30, @hoy), 7200000.00, 0.00, 7200000.00, NULL, DATEADD(DAY, -30, @hoy), @ing),
    (@obraId, N'Equipos', N'Alquiler de mezcladora y vibrador, 30 días', N'Alquilequipos Oriente', N'890912345-9', N'FE-8812',
     DATEADD(DAY, -40, @hoy), 1850000.00, 351500.00, 2201500.00, NULL, DATEADD(DAY, -40, @hoy), @ing),
    (@obraId, N'Transporte', N'Acarreo de agregados y retiro de escombros', N'Transportes La Ceja', N'1036987654', N'RC-0331',
     DATEADD(DAY, -35, @hoy), 980000.00, 0.00, 980000.00, NULL, DATEADD(DAY, -35, @hoy), @ing),
    (@obraId, N'Subcontratos', N'Excavación mecánica para cimentación', N'Movimientos de Tierra Antioquia S.A.S.', N'900765432-6', N'FE-2210',
     DATEADD(DAY, -52, @hoy), 3400000.00, 646000.00, 4046000.00, NULL, DATEADD(DAY, -52, @hoy), @ing);

/* Avances (35 % acumulado) */
INSERT INTO dbo.AvancesObra (ObraId, RegistradoPorUsuarioId, Fecha, Descripcion, PorcentajeAvance, Imagenes) VALUES
    (@obraId, @ing, DATEADD(DAY, -40, @hoy), N'Cimentación terminada: zapatas y vigas de amarre fundidas.', 15.00, NULL),
    (@obraId, @ing, DATEADD(DAY, -12, @hoy), N'Mampostería al 60 % y columnetas fundidas.', 20.00, NULL);

/* Pagos del cliente */
INSERT INTO dbo.PagosObra (ObraId, Tipo, Valor, FechaPago, MedioPago, Referencia, Observacion, FechaRegistro, RegistradoPorUsuarioId) VALUES
    (@obraId, N'Anticipo', 27213750.00, DATEADD(DAY, -65, @hoy), N'Transferencia', N'TRX-554210', N'30 % del contrato', DATEADD(DAY, -65, @hoy), @admin),
    (@obraId, N'Abono',    18000000.00, DATEADD(DAY, -20, @hoy), N'Transferencia', N'TRX-561877', N'Corte de obra 1', DATEADD(DAY, -20, @hoy), @admin);

COMMIT TRANSACTION;

PRINT 'Datos de demostración creados: obra "Casa campestre Rionegro" y cotización ' + @numero + '.';
GO
