/*
CIVIX - 009 Obras archivadas
Requisito: al "eliminar" una obra no se borra del todo; pasa a la sección "Obras archivadas".
  - Archivada: 1 si la obra está archivada (sale de las listas, del inicio y de los selectores).
  - FechaArchivado y ArchivadaPorUsuarioId: cuándo y quién la archivó.
  - Una obra archivada conserva sus avances, fotos, materiales y cotización, y se puede restaurar.
  - Solo una obra archivada y sin historial se puede eliminar de forma definitiva.

Se ejecuta DESPUÉS de 008. Es seguro ejecutarlo más de una vez.
Las obras que ya existen quedan activas (Archivada = 0).
*/
USE [CIVIX];
GO

IF COL_LENGTH('dbo.Obras', 'Archivada') IS NULL
    ALTER TABLE dbo.Obras ADD Archivada BIT NOT NULL
        CONSTRAINT DF_Obras_Archivada DEFAULT (0) WITH VALUES;
GO

IF COL_LENGTH('dbo.Obras', 'FechaArchivado') IS NULL
    ALTER TABLE dbo.Obras ADD FechaArchivado DATETIME2(7) NULL;
GO

IF COL_LENGTH('dbo.Obras', 'ArchivadaPorUsuarioId') IS NULL
    ALTER TABLE dbo.Obras ADD ArchivadaPorUsuarioId INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Obras_ArchivadaPor')
    ALTER TABLE dbo.Obras WITH CHECK
        ADD CONSTRAINT FK_Obras_ArchivadaPor FOREIGN KEY (ArchivadaPorUsuarioId) REFERENCES dbo.Usuarios (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Obras_Archivada' AND object_id = OBJECT_ID('dbo.Obras'))
    CREATE INDEX IX_Obras_Archivada ON dbo.Obras (Archivada);
GO

/* Verificación */
SELECT
    SUM(CASE WHEN Archivada = 0 THEN 1 ELSE 0 END) AS ObrasActivas,
    SUM(CASE WHEN Archivada = 1 THEN 1 ELSE 0 END) AS ObrasArchivadas
FROM dbo.Obras;
GO
