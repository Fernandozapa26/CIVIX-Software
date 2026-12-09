# SQL Server — CIVIX

El esquema de CIVIX se crea con scripts SQL versionados. No se usan migraciones de Entity Framework Core:
EF Core solo mapea las tablas que crean estos scripts (`backend/civix-backend/Data/Configurations`).

## Requisitos

- SQL Server 2019 o superior. En desarrollo se usa **Express LocalDB** (`(localdb)\MSSQLLocalDB`).
- SSMS o `sqlcmd`.

`001_creacion_inicial.sql` crea la base en la carpeta de datos predeterminada de la instancia y ajusta el
nivel de compatibilidad a la versión del motor, así que no hay que editarlo antes de ejecutarlo.

## Orden de ejecución

| Orden | Script | Qué hace | ¿Se puede repetir? |
|---|---|---|---|
| 1 | `scripts/001_creacion_inicial.sql` | Crea la base `CIVIX`, 10 tablas, llaves, restricciones y los roles 1 Administrador, 2 Ingeniero y 3 Cliente | No (crea la base) |
| 2 | `scripts/002_datos_prueba_auth.sql` | Cuentas de prueba y obra de demostración (**solo desarrollo**) | Sí |
| 3 | `scripts/004_materiales_estados_retiros.sql` | Estados de materiales por obra, cotización asociada y tabla `RetirosMaterial` | Sí |
| 4 | `scripts/005_columnas_obras_avances.sql` | Columnas nuevas de Obras y Avances | Sí |
| 5 | `scripts/006_cotizaciones.sql` | Datos del proyecto cotizado y de la aprobación | Sí |
| 6 | `scripts/007_precios_materiales.sql` | Precio unitario en el catálogo de materiales y en cada material registrado en una obra (control financiero) | Sí |
| 7 | `scripts/008_avance_acumulado.sql` | Recalcula el avance de cada obra como la suma de sus avances (tope 100 %) y deja Finalizadas las que llegan al 100 % | Sí |
| 8 | `scripts/009_obras_archivadas.sql` | Columnas para archivar obras (Archivada, FechaArchivado, ArchivadaPorUsuarioId) | Sí |

El script [`scripts/opcional/usuario_aplicacion.sql`](scripts/opcional/usuario_aplicacion.sql) crea el login `civix_app` con
permisos solo de lectura y escritura para que la API no use una cuenta con privilegios amplios fuera de desarrollo.

No existe un script 003 activo: las versiones antiguas del esquema están en [`scripts/historico`](scripts/historico)
y **no se ejecutan**.

```powershell
cd database\scripts
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 001_creacion_inicial.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 002_datos_prueba_auth.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 004_materiales_estados_retiros.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 005_columnas_obras_avances.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 006_cotizaciones.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 007_precios_materiales.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 008_avance_acumulado.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 009_obras_archivadas.sql
```

## Verificación

```sql
USE CIVIX;
SELECT
  (SELECT COUNT(*) FROM sys.tables)            AS Tablas,             -- 11
  (SELECT COUNT(*) FROM sys.foreign_keys)      AS LlavesForaneas,     -- 18
  (SELECT COUNT(*) FROM sys.check_constraints) AS RestriccionesCheck; -- 9
```

## Cambios nuevos al esquema

- Crear un archivo con el siguiente número: `010_descripcion.sql`.
- Empezar con `USE [CIVIX];` y proteger cada cambio con `IF COL_LENGTH(...) IS NULL` o `IF NOT EXISTS (...)`
  para que el script se pueda ejecutar varias veces.
- Tomar un respaldo antes de ejecutarlo: los scripts no tienen versión de reversa.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "BACKUP DATABASE [CIVIX] TO DISK = N'C:\Respaldos\CIVIX.bak' WITH INIT, CHECKSUM"
```
