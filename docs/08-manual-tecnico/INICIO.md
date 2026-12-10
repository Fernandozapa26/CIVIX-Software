# Instalación y ejecución local (Windows / PowerShell)

Guía para dejar CIVIX funcionando en un equipo nuevo. El detalle de operación, respaldo y solución de
problemas está en el *Manual Técnico y de Operación* (CIVIX-MT-01).

## 1. Requisitos

| Software | Versión | Comprobar |
|---|---|---|
| Git | 2.40 o superior | `git --version` |
| .NET SDK | 10.0.x | `dotnet --version` |
| Node.js | `^20.19.0`, `^22.12.0` o `>=24.0.0` (recomendado 22 LTS) | `node --version` |
| npm | 11 | `npm --version` |
| SQL Server Express LocalDB | 2019 o superior | `sqllocaldb info` |
| SSMS o sqlcmd | Cualquiera reciente | `sqlcmd -?` |

Angular CLI **no** se instala de forma global: el proyecto trae la suya (`npm start` o `npx ng ...`).

> No clones el proyecto dentro de una carpeta sincronizada por OneDrive: la sincronización de
> `node_modules` vuelve lenta la instalación y puede bloquear archivos.

## 2. Clonar

```powershell
git clone https://github.com/Fernandozapa26/CIVIX-Software.git
cd CIVIX-Software
```

## 3. Base de datos

```powershell
sqllocaldb start MSSQLLocalDB
cd database\scripts
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 001_creacion_inicial.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 002_datos_prueba_auth.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 004_materiales_estados_retiros.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 005_columnas_obras_avances.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 006_cotizaciones.sql
cd ..\..
```

Comprobar que hay 11 tablas:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d CIVIX -Q "SELECT COUNT(*) FROM sys.tables"
```

Más detalles en [`database/README.md`](../../database/README.md).

## 4. Configuración del backend

Crear `backend/civix-backend/appsettings.Development.json` (Git lo ignora):

```json
{
  "ConnectionStrings": {
    "CivixConnection": "Server=(localdb)\\MSSQLLocalDB;Database=CIVIX;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": { "Key": "<clave-aleatoria-de-al-menos-32-caracteres>" },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Puerto": 587,
    "UsarSsl": true,
    "Usuario": "<cuenta>@gmail.com",
    "Password": "<contraseña-de-aplicación>",
    "Remitente": "<cuenta>@gmail.com"
  }
}
```

- `Jwt:Key`: si falta, en desarrollo la API usa una clave temporal y los usuarios deben volver a iniciar
  sesión cada vez que se reinicia. Para generar una:
  `[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }) -as [byte[]])`
- `Smtp`: opcional en desarrollo. Sin `Host`, el enlace de recuperación de contraseña y el código de verificación
  del registro se muestran en la consola de la API. Con Gmail, `Password` debe ser una **contraseña de aplicación**.
  En el servidor (Azure) es **obligatorio**: sin él nadie puede verificar su correo al registrarse. Ver
  [Envío del correo (SMTP)](MODULO-AUTENTICACION.md#envío-del-correo-smtp).

La lista completa de variables está en [`.env.example`](../../.env.example).

## 5. Ejecutar

Terminal 1 — API (`http://localhost:5067`):

```powershell
cd backend\civix-backend
dotnet run --launch-profile http
```

Terminal 2 — frontend (`http://localhost:4200`):

```powershell
cd frontend\civix-front
npm ci
npm start
```

## 6. Verificar

1. `Invoke-RestMethod http://localhost:5067/health` responde *Healthy* (la API llega a la base de datos).
2. En `http://localhost:4200` iniciar sesión con `admin@civix.co` / `Admin123`.
3. El panel de Inicio carga sus indicadores (la API llega a la base de datos).

## Problemas frecuentes

| Síntoma | Solución |
|---|---|
| `ng` no se reconoce | Usar `npm start` o `npx ng serve`. |
| La API no conecta con la base | `sqllocaldb start MSSQLLocalDB` y revisar `CivixConnection`. |
| Error 401 después de reiniciar la API | Configurar `Jwt:Key` en `appsettings.Development.json`. |
| El puerto 5067 o 4200 está ocupado | `netstat -ano \| findstr :5067` y cerrar el proceso. |
| No llega el correo de recuperación | Revisar la contraseña de aplicación de Gmail y el puerto 587. |
