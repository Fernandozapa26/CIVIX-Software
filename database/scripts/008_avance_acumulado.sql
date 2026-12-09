/*
CIVIX - 008 Avance acumulado de las obras
Requisito: los avances de una misma obra se acumulan.
  - Desde esta versión, el avance de la obra es la SUMA de lo que aporta cada avance registrado,
    con tope de 100 %. Antes se tomaba solo el porcentaje del último avance.
  - Una obra que llega al 100 % pasa a "Finalizada".

Este script recalcula las obras que ya existen con la regla nueva; la API la aplica sola
cada vez que se crea, edita o elimina un avance.

Se ejecuta DESPUÉS de 007. Es seguro ejecutarlo más de una vez.
Revisa el resultado: las obras cuyos avances sumen 100 % o más quedan en 100 % y Finalizada.
*/
USE [CIVIX];
GO

/* 1. Avance acumulado por obra (las obras sin avances quedan en 0) */
UPDATE o
SET o.Avance = CAST(ROUND(
        CASE WHEN ISNULL(a.Total, 0) > 100 THEN 100 ELSE ISNULL(a.Total, 0) END, 0) AS INT)
FROM dbo.Obras AS o
LEFT JOIN (
    SELECT ObraId, SUM(ISNULL(PorcentajeAvance, 0)) AS Total
    FROM dbo.AvancesObra
    GROUP BY ObraId
) AS a ON a.ObraId = o.Id;
GO

/* 2. Las obras al 100 % quedan Finalizadas */
UPDATE dbo.Obras
SET Estado = N'Finalizada'
WHERE Avance >= 100 AND Estado <> N'Finalizada';
GO

/* 3. Verificación: avance y estado de cada obra */
SELECT o.Id, o.Nombre, o.Avance, o.Estado,
       (SELECT COUNT(*) FROM dbo.AvancesObra a WHERE a.ObraId = o.Id) AS AvancesRegistrados
FROM dbo.Obras AS o
ORDER BY o.Id;
GO
