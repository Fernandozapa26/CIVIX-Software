using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using civix_backend.Data;
using civix_backend.Models;

namespace civix_backend.Tests.Infraestructura
{
    /// <summary>
    /// Contexto de pruebas: el mismo modelo de CIVIX, con los fragmentos propios de SQL Server
    /// reemplazados por su equivalente en SQLite (SYSDATETIME, CONVERT y nvarchar(max)).
    /// El código de producción no cambia.
    /// </summary>
    public sealed class ContextoPrueba : CivixDbContext
    {
        public ContextoPrueba(DbContextOptions<CivixDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            foreach (var entidad in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var propiedad in entidad.GetProperties())
                {
                    if (propiedad.GetDefaultValueSql() == "SYSDATETIME()")
                    {
                        propiedad.SetDefaultValueSql("CURRENT_TIMESTAMP");
                    }

                    if (propiedad.GetColumnType()?.Contains("(max)", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        // nvarchar(max) / varbinary(max) no existen en SQLite.
                        propiedad.SetColumnType("TEXT");
                    }

                    if (propiedad.GetComputedColumnSql() is not null)
                    {
                        // Subtotal = Cantidad × PrecioUnitario redondeado a 2 decimales.
                        propiedad.SetComputedColumnSql("ROUND([Cantidad] * [PrecioUnitario], 2)");
                    }
                }
            }
        }
    }

    /// <summary>
    /// Base de datos SQLite en memoria con los roles y cuatro usuarios de prueba.
    /// Cada prueba crea la suya, así no comparten datos.
    /// </summary>
    public sealed class BaseDatosPrueba : IDisposable
    {
        public const int AdminId = 1;
        public const int IngenieroId = 2;
        public const int OtroIngenieroId = 3;
        public const int ClienteId = 4;

        private readonly SqliteConnection _conexion;
        private readonly DbContextOptions<CivixDbContext> _opciones;

        public BaseDatosPrueba()
        {
            _conexion = new SqliteConnection("DataSource=:memory:");
            _conexion.Open();

            _opciones = new DbContextOptionsBuilder<CivixDbContext>()
                .UseSqlite(_conexion)
                .Options;

            using var contexto = NuevoContexto();
            contexto.Database.EnsureCreated();
            Sembrar(contexto);
        }

        /// <summary>Contexto nuevo sobre la misma base (útil para verificar lo que quedó guardado).</summary>
        public CivixDbContext NuevoContexto() => new ContextoPrueba(_opciones);

        public static ClaimsPrincipal Como(int usuarioId, string rol)
        {
            var identidad = new ClaimsIdentity(
                new[] { new Claim("sub", usuarioId.ToString()), new Claim("role", rol) },
                authenticationType: "Prueba",
                nameType: "name",
                roleType: "role");

            return new ClaimsPrincipal(identidad);
        }

        public static ClaimsPrincipal Admin => Como(AdminId, RolesSistema.Administrador);
        public static ClaimsPrincipal Ingeniero => Como(IngenieroId, RolesSistema.Ingeniero);
        public static ClaimsPrincipal OtroIngeniero => Como(OtroIngenieroId, RolesSistema.Ingeniero);
        public static ClaimsPrincipal Cliente => Como(ClienteId, RolesSistema.Cliente);

        private static void Sembrar(CivixDbContext contexto)
        {
            contexto.Roles.AddRange(
                new Rol { Id = RolesSistema.AdministradorId, Nombre = RolesSistema.Administrador },
                new Rol { Id = RolesSistema.IngenieroId, Nombre = RolesSistema.Ingeniero },
                new Rol { Id = RolesSistema.ClienteId, Nombre = RolesSistema.Cliente });

            var hasher = new PasswordHasher<Usuario>();

            Usuario Crear(int id, string nombre, string correo, int rolId)
            {
                var usuario = new Usuario
                {
                    Id = id,
                    Nombre = nombre,
                    Correo = correo,
                    Activo = true,
                    FechaCreacion = DateTime.Now
                };
                usuario.PasswordHash = hasher.HashPassword(usuario, "Clave123!");
                usuario.UsuariosRoles.Add(new UsuarioRol { UsuarioId = id, RolId = rolId });
                return usuario;
            }

            contexto.Usuarios.AddRange(
                Crear(AdminId, "Admin Prueba", "admin@civix.test", RolesSistema.AdministradorId),
                Crear(IngenieroId, "Ingeniero Prueba", "ingeniero@civix.test", RolesSistema.IngenieroId),
                Crear(OtroIngenieroId, "Otro Ingeniero", "otro@civix.test", RolesSistema.IngenieroId),
                Crear(ClienteId, "Cliente Prueba", "cliente@civix.test", RolesSistema.ClienteId));

            contexto.SaveChanges();
        }

        public void Dispose() => _conexion.Dispose();
    }
}
