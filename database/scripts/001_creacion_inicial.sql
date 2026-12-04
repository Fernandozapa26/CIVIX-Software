USE [master]
GO
/*
CIVIX - 001: Creación inicial de la base de datos (10 tablas, llaves, restricciones y roles)
Orden de ejecución: 001 -> 002 -> 004 -> 005 -> 006 (ver database/README.md).
Requisitos: SQL Server 2019 o superior, incluido Express LocalDB.
- La base se crea en la carpeta de datos predeterminada de la instancia (sin rutas fijas).
- El nivel de compatibilidad se ajusta a la versión del motor (150, 160 o 170).
*/
CREATE DATABASE [CIVIX]
GO
DECLARE @version int = CONVERT(int, SERVERPROPERTY('ProductMajorVersion'));
DECLARE @nivel int = CASE WHEN @version >= 17 THEN 170 ELSE @version * 10 END;
DECLARE @sql nvarchar(200) = N'ALTER DATABASE [CIVIX] SET COMPATIBILITY_LEVEL = ' + CONVERT(nvarchar(3), @nivel);
EXEC (@sql);
GO
IF (1 = FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'))
begin
EXEC [CIVIX].[dbo].[sp_fulltext_database] @action = 'enable'
end
GO
ALTER DATABASE [CIVIX] SET ANSI_NULL_DEFAULT OFF 
GO
ALTER DATABASE [CIVIX] SET ANSI_NULLS OFF 
GO
ALTER DATABASE [CIVIX] SET ANSI_PADDING OFF 
GO
ALTER DATABASE [CIVIX] SET ANSI_WARNINGS OFF 
GO
ALTER DATABASE [CIVIX] SET ARITHABORT OFF 
GO
ALTER DATABASE [CIVIX] SET AUTO_CLOSE ON 
GO
ALTER DATABASE [CIVIX] SET AUTO_SHRINK OFF 
GO
ALTER DATABASE [CIVIX] SET AUTO_UPDATE_STATISTICS ON 
GO
ALTER DATABASE [CIVIX] SET CURSOR_CLOSE_ON_COMMIT OFF 
GO
ALTER DATABASE [CIVIX] SET CURSOR_DEFAULT  GLOBAL 
GO
ALTER DATABASE [CIVIX] SET CONCAT_NULL_YIELDS_NULL OFF 
GO
ALTER DATABASE [CIVIX] SET NUMERIC_ROUNDABORT OFF 
GO
ALTER DATABASE [CIVIX] SET QUOTED_IDENTIFIER OFF 
GO
ALTER DATABASE [CIVIX] SET RECURSIVE_TRIGGERS OFF 
GO
ALTER DATABASE [CIVIX] SET  ENABLE_BROKER 
GO
ALTER DATABASE [CIVIX] SET AUTO_UPDATE_STATISTICS_ASYNC OFF 
GO
ALTER DATABASE [CIVIX] SET DATE_CORRELATION_OPTIMIZATION OFF 
GO
ALTER DATABASE [CIVIX] SET TRUSTWORTHY OFF 
GO
ALTER DATABASE [CIVIX] SET ALLOW_SNAPSHOT_ISOLATION OFF 
GO
ALTER DATABASE [CIVIX] SET PARAMETERIZATION SIMPLE 
GO
ALTER DATABASE [CIVIX] SET READ_COMMITTED_SNAPSHOT OFF 
GO
ALTER DATABASE [CIVIX] SET HONOR_BROKER_PRIORITY OFF 
GO
ALTER DATABASE [CIVIX] SET RECOVERY SIMPLE 
GO
ALTER DATABASE [CIVIX] SET  MULTI_USER 
GO
ALTER DATABASE [CIVIX] SET PAGE_VERIFY CHECKSUM  
GO
ALTER DATABASE [CIVIX] SET DB_CHAINING OFF 
GO
ALTER DATABASE [CIVIX] SET FILESTREAM( NON_TRANSACTED_ACCESS = OFF ) 
GO
ALTER DATABASE [CIVIX] SET TARGET_RECOVERY_TIME = 60 SECONDS 
GO
ALTER DATABASE [CIVIX] SET DELAYED_DURABILITY = DISABLED 
GO
-- OPTIMIZED_LOCKING solo existe desde SQL Server 2025 (versión 17).
IF CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) >= 17
    EXEC (N'ALTER DATABASE [CIVIX] SET OPTIMIZED_LOCKING = OFF');
GO
ALTER DATABASE [CIVIX] SET ACCELERATED_DATABASE_RECOVERY = OFF  
GO
ALTER DATABASE [CIVIX] SET QUERY_STORE = ON
GO
ALTER DATABASE [CIVIX] SET QUERY_STORE (OPERATION_MODE = READ_WRITE, CLEANUP_POLICY = (STALE_QUERY_THRESHOLD_DAYS = 30), DATA_FLUSH_INTERVAL_SECONDS = 900, INTERVAL_LENGTH_MINUTES = 60, MAX_STORAGE_SIZE_MB = 1000, QUERY_CAPTURE_MODE = AUTO, SIZE_BASED_CLEANUP_MODE = AUTO, MAX_PLANS_PER_QUERY = 200, WAIT_STATS_CAPTURE_MODE = ON)
GO
USE [CIVIX]
GO
/****** Object:  Table [dbo].[AvancesObra]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AvancesObra](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [ObraId] [int] NOT NULL,
    [RegistradoPorUsuarioId] [int] NOT NULL,
    [Fecha] [date] NOT NULL,
    [Descripcion] [nvarchar](1500) NOT NULL,
    [PorcentajeAvance] [decimal](5, 2) NULL,
    [Imagenes] [nvarchar](max) NULL,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CotizacionDetalles]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CotizacionDetalles](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [CotizacionId] [int] NOT NULL,
    [Concepto] [nvarchar](250) NOT NULL,
    [Cantidad] [decimal](18, 3) NOT NULL,
    [PrecioUnitario] [decimal](18, 2) NOT NULL,
    [Subtotal]  AS (CONVERT([decimal](18,2),[Cantidad]*[PrecioUnitario])) PERSISTED,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Cotizaciones]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Cotizaciones](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Numero] [nvarchar](30) NOT NULL,
    [Fecha] [date] NOT NULL,
    [ObraId] [int] NULL,
    [CreadoPorUsuarioId] [int] NOT NULL,
    [ClienteId] [int] NULL, -- Añadido para asociar el cliente directamente
    [Estado] [nvarchar](30) NOT NULL,
    [Total] [decimal](18, 2) NOT NULL,
    [Activo] [bit] NOT NULL, -- Añadido para borrado lógico
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Materiales]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Materiales](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Nombre] [nvarchar](150) NOT NULL,
    [UnidadMedida] [nvarchar](30) NOT NULL,
    [Descripcion] [nvarchar](500) NULL,
    [Activo] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ObraMateriales]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ObraMateriales](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [ObraId] [int] NOT NULL,
    [MaterialId] [int] NOT NULL,
    [Cantidad] [decimal](18, 3) NOT NULL,
    [FechaRegistro] [datetime2](7) NOT NULL,
    [RegistradoPorUsuarioId] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Obras]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Obras](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Nombre] [nvarchar](150) NOT NULL,
    [Descripcion] [nvarchar](1000) NULL,
    [Cliente] [nvarchar](150) NULL,
    [Ubicacion] [nvarchar](250) NULL,
    [FechaInicio] [date] NULL,
    [FechaFinEstimada] [date] NULL,
    [Estado] [nvarchar](30) NOT NULL,
    [Presupuesto] [decimal](18,2) NOT NULL DEFAULT(0),
    [Avance] [int] NOT NULL DEFAULT(0),
    [Personal] [int] NOT NULL DEFAULT(0),
    [FechaCreacion] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ObraUsuarios]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ObraUsuarios](
    [ObraId] [int] NOT NULL,
    [UsuarioId] [int] NOT NULL,
    [FechaAsignacion] [datetime2](7) NOT NULL,
    [Activo] [bit] NOT NULL,
 CONSTRAINT [PK_ObraUsuarios] PRIMARY KEY CLUSTERED 
(
    [ObraId] ASC,
    [UsuarioId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Roles]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Roles](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Nombre] [nvarchar](50) NOT NULL,
    [Descripcion] [nvarchar](200) NULL,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Usuarios]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Usuarios](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Nombre] [nvarchar](150) NOT NULL,
    [Correo] [nvarchar](255) NOT NULL,
    [PasswordHash] [nvarchar](500) NOT NULL,
    [Activo] [bit] NOT NULL,
    [FechaCreacion] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[UsuariosRoles]    Script Date: 23/10/2026 6:51:50 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[UsuariosRoles](
    [UsuarioId] [int] NOT NULL,
    [RolId] [int] NOT NULL,
 CONSTRAINT [PK_UsuariosRoles] PRIMARY KEY CLUSTERED 
(
    [UsuarioId] ASC,
    [RolId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET IDENTITY_INSERT [dbo].[Roles] ON 

INSERT [dbo].[Roles] ([Id], [Nombre], [Descripcion]) VALUES (1, N'Administrador', N'Administración general del sistema')
INSERT [dbo].[Roles] ([Id], [Nombre], [Descripcion]) VALUES (2, N'Ingeniero', N'Gestión técnica de las obras')
INSERT [dbo].[Roles] ([Id], [Nombre], [Descripcion]) VALUES (3, N'Cliente', N'Consulta autorizada de avances')
SET IDENTITY_INSERT [dbo].[Roles] OFF
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__Cotizaci__7E532BC6622A089B]    Script Date: 23/10/2026 6:51:50 ******/
ALTER TABLE [dbo].[Cotizaciones] ADD UNIQUE NONCLUSTERED 
(
    [Numero] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__Roles__75E3EFCF13EB4852]    Script Date: 23/10/2026 6:51:50 ******/
ALTER TABLE [dbo].[Roles] ADD UNIQUE NONCLUSTERED 
(
    [Nombre] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__Usuarios__60695A19A210E905]    Script Date: 23/10/2026 6:51:50 ******/
ALTER TABLE [dbo].[Usuarios] ADD UNIQUE NONCLUSTERED 
(
    [Correo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Cotizaciones] ADD  DEFAULT (CONVERT([date],getdate())) FOR [Fecha]
GO
ALTER TABLE [dbo].[Cotizaciones] ADD  DEFAULT ('Borrador') FOR [Estado]
GO
ALTER TABLE [dbo].[Cotizaciones] ADD  DEFAULT ((0)) FOR [Total]
GO
ALTER TABLE [dbo].[Cotizaciones] ADD  DEFAULT ((1)) FOR [Activo] -- Valor por defecto para borrado lógico
GO
ALTER TABLE [dbo].[Materiales] ADD  DEFAULT ((1)) FOR [Activo]
GO
ALTER TABLE [dbo].[ObraMateriales] ADD  DEFAULT (sysdatetime()) FOR [FechaRegistro]
GO
ALTER TABLE [dbo].[Obras] ADD  DEFAULT ('Planeada') FOR [Estado]
GO
ALTER TABLE [dbo].[Obras] ADD  DEFAULT (sysdatetime()) FOR [FechaCreacion]
GO
ALTER TABLE [dbo].[ObraUsuarios] ADD  DEFAULT (sysdatetime()) FOR [FechaAsignacion]
GO
ALTER TABLE [dbo].[ObraUsuarios] ADD  DEFAULT ((1)) FOR [Activo]
GO
ALTER TABLE [dbo].[Usuarios] ADD  DEFAULT ((1)) FOR [Activo]
GO
ALTER TABLE [dbo].[Usuarios] ADD  DEFAULT (sysdatetime()) FOR [FechaCreacion]
GO
ALTER TABLE [dbo].[AvancesObra]  WITH CHECK ADD  CONSTRAINT [FK_AvancesObra_Obras] FOREIGN KEY([ObraId])
REFERENCES [dbo].[Obras] ([Id])
GO
ALTER TABLE [dbo].[AvancesObra] CHECK CONSTRAINT [FK_AvancesObra_Obras]
GO
ALTER TABLE [dbo].[AvancesObra]  WITH CHECK ADD  CONSTRAINT [FK_AvancesObra_Usuarios] FOREIGN KEY([RegistradoPorUsuarioId])
REFERENCES [dbo].[Usuarios] ([Id])
GO
ALTER TABLE [dbo].[AvancesObra] CHECK CONSTRAINT [FK_AvancesObra_Usuarios]
GO
ALTER TABLE [dbo].[CotizacionDetalles]  WITH CHECK ADD  CONSTRAINT [FK_CotizacionDetalles_Cotizaciones] FOREIGN KEY([CotizacionId])
REFERENCES [dbo].[Cotizaciones] ([Id])
GO
ALTER TABLE [dbo].[CotizacionDetalles] CHECK CONSTRAINT [FK_CotizacionDetalles_Cotizaciones]
GO
ALTER TABLE [dbo].[Cotizaciones]  WITH CHECK ADD  CONSTRAINT [FK_Cotizaciones_Obras] FOREIGN KEY([ObraId])
REFERENCES [dbo].[Obras] ([Id])
GO
ALTER TABLE [dbo].[Cotizaciones] CHECK CONSTRAINT [FK_Cotizaciones_Obras]
GO
ALTER TABLE [dbo].[Cotizaciones]  WITH CHECK ADD  CONSTRAINT [FK_Cotizaciones_Usuarios] FOREIGN KEY([CreadoPorUsuarioId])
REFERENCES [dbo].[Usuarios] ([Id])
GO
ALTER TABLE [dbo].[Cotizaciones] CHECK CONSTRAINT [FK_Cotizaciones_Usuarios]
GO
ALTER TABLE [dbo].[Cotizaciones]  WITH CHECK ADD  CONSTRAINT [FK_Cotizaciones_Clientes] FOREIGN KEY([ClienteId])
REFERENCES [dbo].[Usuarios] ([Id]) -- Llave foránea para asociar el cliente
GO
ALTER TABLE [dbo].[Cotizaciones] CHECK CONSTRAINT [FK_Cotizaciones_Clientes]
GO
ALTER TABLE [dbo].[ObraMateriales]  WITH CHECK ADD  CONSTRAINT [FK_ObraMateriales_Materiales] FOREIGN KEY([MaterialId])
REFERENCES [dbo].[Materiales] ([Id])
GO
ALTER TABLE [dbo].[ObraMateriales] CHECK CONSTRAINT [FK_ObraMateriales_Materiales]
GO
ALTER TABLE [dbo].[ObraMateriales]  WITH CHECK ADD  CONSTRAINT [FK_ObraMateriales_Obras] FOREIGN KEY([ObraId])
REFERENCES [dbo].[Obras] ([Id])
GO
ALTER TABLE [dbo].[ObraMateriales] CHECK CONSTRAINT [FK_ObraMateriales_Obras]
GO
ALTER TABLE [dbo].[ObraMateriales]  WITH CHECK ADD  CONSTRAINT [FK_ObraMateriales_Usuarios] FOREIGN KEY([RegistradoPorUsuarioId])
REFERENCES [dbo].[Usuarios] ([Id])
GO
ALTER TABLE [dbo].[ObraMateriales] CHECK CONSTRAINT [FK_ObraMateriales_Usuarios]
GO
ALTER TABLE [dbo].[ObraUsuarios]  WITH CHECK ADD  CONSTRAINT [FK_ObraUsuarios_Obras] FOREIGN KEY([ObraId])
REFERENCES [dbo].[Obras] ([Id])
GO
ALTER TABLE [dbo].[ObraUsuarios] CHECK CONSTRAINT [FK_ObraUsuarios_Obras]
GO
ALTER TABLE [dbo].[ObraUsuarios]  WITH CHECK ADD  CONSTRAINT [FK_ObraUsuarios_Usuarios] FOREIGN KEY([UsuarioId])
REFERENCES [dbo].[Usuarios] ([Id])
GO
ALTER TABLE [dbo].[ObraUsuarios] CHECK CONSTRAINT [FK_ObraUsuarios_Usuarios]
GO
ALTER TABLE [dbo].[UsuariosRoles]  WITH CHECK ADD  CONSTRAINT [FK_UsuariosRoles_Roles] FOREIGN KEY([RolId])
REFERENCES [dbo].[Roles] ([Id])
GO
ALTER TABLE [dbo].[UsuariosRoles] CHECK CONSTRAINT [FK_UsuariosRoles_Roles]
GO
ALTER TABLE [dbo].[UsuariosRoles]  WITH CHECK ADD  CONSTRAINT [FK_UsuariosRoles_Usuarios] FOREIGN KEY([UsuarioId])
REFERENCES [dbo].[Usuarios] ([Id])
GO
ALTER TABLE [dbo].[UsuariosRoles] CHECK CONSTRAINT [FK_UsuariosRoles_Usuarios]
GO
ALTER TABLE [dbo].[AvancesObra]  WITH CHECK ADD  CONSTRAINT [CK_AvancesObra_Porcentaje] CHECK  (([PorcentajeAvance] IS NULL OR [PorcentajeAvance]>=(0) AND [PorcentajeAvance]<=(100)))
GO
ALTER TABLE [dbo].[AvancesObra] CHECK CONSTRAINT [CK_AvancesObra_Porcentaje]
GO
ALTER TABLE [dbo].[CotizacionDetalles]  WITH CHECK ADD  CONSTRAINT [CK_CotizacionDetalles_Cantidad] CHECK  (([Cantidad]>(0)))
GO
ALTER TABLE [dbo].[CotizacionDetalles] CHECK CONSTRAINT [CK_CotizacionDetalles_Cantidad]
GO
ALTER TABLE [dbo].[CotizacionDetalles]  WITH CHECK ADD  CONSTRAINT [CK_CotizacionDetalles_Precio] CHECK  (([PrecioUnitario]>=(0)))
GO
ALTER TABLE [dbo].[CotizacionDetalles] CHECK CONSTRAINT [CK_CotizacionDetalles_Precio]
GO
ALTER TABLE [dbo].[Cotizaciones]  WITH CHECK ADD  CONSTRAINT [CK_Cotizaciones_Total] CHECK  (([Total]>=(0)))
GO
ALTER TABLE [dbo].[Cotizaciones] CHECK CONSTRAINT [CK_Cotizaciones_Total]
GO
ALTER TABLE [dbo].[ObraMateriales]  WITH CHECK ADD  CONSTRAINT [CK_ObraMateriales_Cantidad] CHECK  (([Cantidad]>(0)))
GO
ALTER TABLE [dbo].[ObraMateriales] CHECK CONSTRAINT [CK_ObraMateriales_Cantidad]
GO
ALTER TABLE [dbo].[Obras]  WITH CHECK ADD  CONSTRAINT [CK_Obras_Fechas] CHECK  (([FechaInicio] IS NULL OR [FechaFinEstimada] IS NULL OR [FechaFinEstimada]>=[FechaInicio]))
GO
ALTER TABLE [dbo].[Obras] CHECK CONSTRAINT [CK_Obras_Fechas]
GO
USE [master]
GO
ALTER DATABASE [CIVIX] SET  READ_WRITE 
GO