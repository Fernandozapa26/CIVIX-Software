# DAT-06 - Prueba de respaldo y restauración (PRC-01)

- Fecha: 2026-12-05 20:38
- Servidor: (localdb)\MSSQLLocalDB
- Respaldo: `C:\Respaldos\CIVIX\CIVIX_20261205_2038.bak` (5.99 MB, BACKUP con CHECKSUM)
- Tiempo total: 1.6 s
- Resultado: **EXITOSA**

## Pasos

- 20:38:00 1. Respaldo creado: C:\Respaldos\CIVIX\CIVIX_20261205_2038.bak (5.99 MB)
- 20:38:00 2. RESTORE VERIFYONLY: el respaldo es válido
- 20:38:01 3. Restaurada como CIVIX_Restaurada en 0.4 s
- 20:38:02 4. Tablas comparadas: 11; coinciden: 11
- 20:38:02 5. CIVIX_Restaurada eliminada (el respaldo .bak se conserva)

## Filas por tabla

| Tabla | CIVIX | CIVIX_Restaurada | Coincide |
|---|---|---|---|
| AvancesObra | 1 | 1 | Sí |
| CotizacionDetalles | 4 | 4 | Sí |
| Cotizaciones | 2 | 2 | Sí |
| Materiales | 4 | 4 | Sí |
| ObraMateriales | 2 | 2 | Sí |
| Obras | 4 | 4 | Sí |
| ObraUsuarios | 8 | 8 | Sí |
| RetirosMaterial | 1 | 1 | Sí |
| Roles | 3 | 3 | Sí |
| Usuarios | 7 | 7 | Sí |
| UsuariosRoles | 7 | 7 | Sí |
