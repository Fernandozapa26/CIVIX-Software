using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using civix_backend.DTOs.Usuarios;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>RF-003: administración de usuarios (CP-020).</summary>
    public class UsuariosServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        private UsuariosService Servicio() => new(_bd.NuevoContexto(), new PasswordHasher<Usuario>());

        [Fact]
        public async Task ElAdministrador_NoPuedeDesactivarSuPropiaCuenta()
        {
            var resultado = await Servicio().CambiarEstadoAsync(Admin, AdminId, activo: false);

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("No puedes desactivar tu propia cuenta.", resultado.Mensaje);
        }

        [Fact]
        public async Task ElAdministrador_NoPuedeQuitarseElRolDeAdministrador()
        {
            var resultado = await Servicio().ActualizarAsync(Admin, AdminId, new ActualizarUsuarioDto
            {
                Nombre = "Admin Prueba",
                Correo = "admin@civix.test",
                RolId = RolesSistema.IngenieroId,
                Activo = true
            });

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("No puedes quitarte el rol de Administrador a ti mismo.", resultado.Mensaje);
        }

        [Fact]
        public async Task ElAdministrador_DesactivaYReactivaOtraCuenta()
        {
            var desactivado = await Servicio().CambiarEstadoAsync(Admin, IngenieroId, activo: false);
            Assert.True(desactivado.Exito, desactivado.Mensaje);
            Assert.False(desactivado.Dato!.Activo);

            var reactivado = await Servicio().CambiarEstadoAsync(Admin, IngenieroId, activo: true);
            Assert.True(reactivado.Dato!.Activo);
        }

        [Fact]
        public async Task CambiarRol_DejaUnSoloRolAlUsuario()
        {
            var resultado = await Servicio().ActualizarAsync(Admin, ClienteId, new ActualizarUsuarioDto
            {
                Nombre = "Cliente Prueba",
                Correo = "cliente@civix.test",
                RolId = RolesSistema.IngenieroId,
                Activo = true
            });

            Assert.True(resultado.Exito, resultado.Mensaje);

            using var ctx = _bd.NuevoContexto();
            var roles = await ctx.UsuariosRoles.Where(ur => ur.UsuarioId == ClienteId).Select(ur => ur.RolId).ToListAsync();
            Assert.Equal(new[] { RolesSistema.IngenieroId }, roles);
        }
    }
}
