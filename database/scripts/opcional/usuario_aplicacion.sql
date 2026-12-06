/*
  CIVIX - Usuario de base de datos con mínimo privilegio para la API (SEG-08)

  En desarrollo con LocalDB la API se conecta con la cuenta de Windows del desarrollador y este script
  no es necesario. En un servidor compartido o de demostración la API debe usar este login, que solo
  puede leer y escribir datos: no puede crear, modificar ni borrar tablas, ni administrar la instancia.

  Requisitos:
    - SQL Server con autenticación mixta (SQL Server y Windows).
    - La base CIVIX ya creada con los scripts 001 a 006.

  Uso (la clave nunca se guarda en el repositorio):
    sqlcmd -S <servidor> -i usuario_aplicacion.sql -v Clave="<clave-segura>"

  Cadena de conexión de la API (variable de entorno, no en appsettings.json):
    ConnectionStrings__CivixConnection=Server=<servidor>;Database=CIVIX;User Id=civix_app;Password=<clave-segura>;TrustServerCertificate=True;
*/
USE [master];
GO
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'civix_app')
    CREATE LOGIN [civix_app] WITH PASSWORD = N'$(Clave)', CHECK_POLICY = ON, DEFAULT_DATABASE = [CIVIX];
GO

USE [CIVIX];
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'civix_app')
    CREATE USER [civix_app] FOR LOGIN [civix_app];
GO

-- Solo lectura y escritura de datos.
ALTER ROLE [db_datareader] ADD MEMBER [civix_app];
ALTER ROLE [db_datawriter] ADD MEMBER [civix_app];
GO

-- Verificación: debe mostrar únicamente db_datareader y db_datawriter.
SELECT r.name AS rol
FROM sys.database_role_members m
JOIN sys.database_principals r ON r.principal_id = m.role_principal_id
JOIN sys.database_principals u ON u.principal_id = m.member_principal_id
WHERE u.name = N'civix_app';
GO
