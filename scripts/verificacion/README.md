# Scripts de verificación

Scripts de PowerShell que generan la evidencia de dos verificaciones de la lista de chequeo.
Se ejecutan desde la raíz del repositorio en Windows y dejan sus resultados en
[`docs/evidence/resultados`](../../docs/evidence/resultados).

| Script | Verifica | Requisitos | Modifica datos |
|---|---|---|---|
| `medir-rendimiento.ps1` | RNF-008: las consultas principales responden en 2 s o menos | API corriendo y cuentas del script 002 | No (solo GET) |
| `probar-restauracion.ps1` | DAT-06 / PRC-01: un respaldo se puede restaurar sin pérdida de datos | `sqlcmd` y la base CIVIX | No: restaura en `CIVIX_Restaurada` y la borra al final |

```powershell
# Si PowerShell bloquea scripts locales, solo para esta ventana:
Set-ExecutionPolicy -Scope Process Bypass

.\scripts\verificacion\probar-restauracion.ps1
.\scripts\verificacion\medir-rendimiento.ps1      # con la API corriendo en otra ventana
```
