# CIVIX — Sistema Inteligente para Gestión y Control de Obras de Construcción

Aplicación web para gestionar obras de construcción: usuarios y roles, obras, avances con fotos,
materiales por obra y cotizaciones con PDF. Proyecto formativo del programa Tecnología en Análisis y
Desarrollo de Software (ADSO) del SENA – CTMA, Regional Antioquia.

**Versión:** 1.1.0 · **Rama de entrega:** `main` · **Etiqueta final:** `v1.1.0`

## Tecnologías

| Capa | Tecnología |
|---|---|
| Frontend | Angular 21 (standalone, signals), TypeScript 5.9, Bootstrap 5.3, jsPDF 4.2 |
| Backend | ASP.NET Core Web API (.NET 10), Entity Framework Core 10, JWT |
| Base de datos | SQL Server 2019 o superior (en desarrollo: Express LocalDB) |

## Módulos y roles

- **Usuarios y seguridad:** inicio de sesión, registro, recuperación de contraseña por correo y administración de usuarios.
- **Obras:** obras con cliente, ingeniero responsable, fechas y presupuesto.
- **Avances:** registro de avances con fotos privadas.
- **Materiales:** catálogo, materiales por obra (Pedido, En bodega, Retirado) y retiros.
- **Cotizaciones:** cotizaciones con ítems, PDF y aprobación que crea la obra automáticamente.
- **Inicio:** panel con indicadores y gráficas según el rol.

Roles: **Administrador** (todo), **Ingeniero** (gestión de sus obras y cotizaciones) y **Cliente** (consulta de sus obras).

## Requisitos

- Git
- .NET SDK 10
- Node.js `^20.19.0 || ^22.12.0 || >=24.0.0` (recomendado 22 LTS) y npm 11
- SQL Server Express LocalDB (o SQL Server 2019+) y SSMS o `sqlcmd`

No hace falta instalar Angular CLI de forma global: se usa la del proyecto con `npm start` o `npx ng`.

## Inicio rápido (Windows / PowerShell)

1. **Clonar**

   ```powershell
   git clone https://github.com/Fernandozapa26/CIVIX-Software.git
   cd CIVIX-Software
   ```

2. **Base de datos:** ejecutar los scripts en este orden (ver [`database/README.md`](database/README.md)):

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
   cd ..\..
   ```

3. **Configuración del backend:** crear `backend/civix-backend/appsettings.Development.json`
   (está en `.gitignore`; nunca se sube al repositorio):

   ```json
   {
     "ConnectionStrings": {
       "CivixConnection": "Server=(localdb)\\MSSQLLocalDB;Database=CIVIX;Trusted_Connection=True;TrustServerCertificate=True;"
     },
     "Jwt": { "Key": "<clave-aleatoria-de-al-menos-32-caracteres>" }
   }
   ```

   Para enviar el correo de recuperación de contraseña se agrega la sección `Smtp`
   (ver [`.env.example`](.env.example)). Sin ella, en desarrollo el enlace se muestra en la consola de la API.

4. **Backend** (terminal 1):

   ```powershell
   cd backend\civix-backend
   dotnet run --launch-profile http
   ```

   La API queda en `http://localhost:5067`.

5. **Frontend** (terminal 2):

   ```powershell
   cd frontend\civix-front
   npm ci
   npm start
   ```

   Abrir `http://localhost:4200`.

6. **Cuentas de prueba** (creadas por `002_datos_prueba_auth.sql`, solo para desarrollo):

   | Rol | Correo | Contraseña |
   |---|---|---|
   | Administrador | admin@civix.co | Admin123 |
   | Ingeniero | ingeniero@civix.co | Ingeniero123 |
   | Cliente | cliente@civix.co | Cliente123 |

## Comandos útiles

| Acción | Carpeta | Comando |
|---|---|---|
| Compilar el backend | `backend/civix-backend` | `dotnet build` |
| Compilar el frontend | `frontend/civix-front` | `npm run build` |
| Pruebas unitarias del frontend | `frontend/civix-front` | `npm test -- --watch=false` |
| Pruebas del backend (xUnit) | `backend/civix-backend.Tests` | `dotnet test` |
| Revisar el código del frontend (ESLint) | `frontend/civix-front` | `npm run lint` |
| Auditar dependencias | ambas | `npm audit` · `dotnet list package --vulnerable --include-transitive` |

## Estructura del repositorio

```text
CIVIX-Software/
├── backend/civix-backend/    API REST: Controllers, Services, Data (EF Core), Models, DTOs, Configuration
├── backend/civix-backend.Tests/  Pruebas automatizadas del backend (xUnit + SQLite en memoria)
├── database/
│   ├── README.md             Orden de ejecución de los scripts
│   ├── diagrams/             Modelo de datos en Mermaid
│   └── scripts/              001 a 009 (historico/ guarda versiones antiguas que no se ejecutan)
├── docs/                     Documentación por fases; manual técnico por módulo en docs/08-manual-tecnico
├── frontend/civix-front/     SPA Angular: core, features, layouts, shared
├── infra/                    Reservado para contenedores (vacío en la v1.0)
├── .github/                  Pipeline de CI y plantillas de Pull Request e issues
├── CHANGELOG.md · LICENSE · SECURITY.md · CONTRIBUTING.md
└── .env.example              Variables de configuración con valores ficticios
```

## Documentación

- Índice de los documentos oficiales del proyecto y sus versiones: [`docs/README.md`](docs/README.md)
- Guía de instalación detallada: [`docs/08-manual-tecnico/INICIO.md`](docs/08-manual-tecnico/INICIO.md)
- Ambientes (desarrollo, CI y demostración) y verificación con `GET /health`: [`docs/08-manual-tecnico/AMBIENTES.md`](docs/08-manual-tecnico/AMBIENTES.md)
- Módulos: [Autenticación](docs/08-manual-tecnico/MODULO-AUTENTICACION.md) ·
  [Materiales](docs/08-manual-tecnico/MODULO-MATERIALES.md) ·
  [Cotizaciones](docs/08-manual-tecnico/MODULO-COTIZACIONES.md) ·
  [Inicio](docs/08-manual-tecnico/MODULO-INICIO.md)
- Decisiones técnicas: [`docs/adr`](docs/adr)
- Convenciones de colaboración: [`CONTRIBUTING.md`](CONTRIBUTING.md)
- Historial de versiones: [`CHANGELOG.md`](CHANGELOG.md)
- Índice de evidencias: [`docs/evidence`](docs/evidence/README.md)
- Reporte de vulnerabilidades: [`SECURITY.md`](SECURITY.md)

## Equipo

| Integrante | Responsabilidades en el código |
|---|---|
| **Fernando José Zapa Portillo** | Coordinación, integración y revisión de Pull Requests; módulos de Materiales (catálogo, estados y retiros), Cotizaciones (PDF y aprobación que crea la obra) e Inicio. |
| **Juan David Londoño Goez** | Base de datos; autenticación (login, registro, JWT y roles), administración de usuarios y recuperación de contraseña; sistema de diseño, gráficas y modo oscuro; actualización de dependencias. |
| **Juan Daniel Paniagua Tapias** | Módulos de Obras y Avances con fotografías protegidas y visor; página pública (landing). |

El detalle de cada aporte se puede verificar en el historial de commits y Pull Requests.

## Licencia

Distribuido bajo la licencia MIT. Ver [`LICENSE`](LICENSE).
