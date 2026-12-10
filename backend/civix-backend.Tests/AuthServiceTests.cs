using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using civix_backend.Configuration;
using civix_backend.DTOs.Auth;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>RF-001 y RF-013 (CP-001 a CP-003); RNF-001 (contraseñas con hash) y regla RN-010.</summary>
    public class AuthServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        private static readonly JwtOptions Jwt = new()
        {
            Key = "clave-de-pruebas-de-civix-con-mas-de-32-caracteres",
            ExpiracionMinutos = 480
        };

        public void Dispose() => _bd.Dispose();

        private AuthService Servicio() => new(_bd.NuevoContexto(), new PasswordHasher<Usuario>(), Jwt);

        [Fact]
        public async Task Login_ConCredencialesValidas_DevuelveTokenDeOchoHorasConElRol()
        {
            var antes = DateTime.UtcNow;

            var respuesta = await Servicio().LoginAsync(new LoginDto { Correo = " Ingeniero@CIVIX.test ", Password = "Clave123!" });

            Assert.NotNull(respuesta);
            Assert.False(string.IsNullOrWhiteSpace(respuesta!.Token));
            Assert.Equal(IngenieroId, respuesta.UsuarioId);
            Assert.Equal(new[] { RolesSistema.Ingeniero }, respuesta.Roles);
            Assert.InRange(respuesta.ExpiraEn, antes.AddHours(8).AddMinutes(-1), DateTime.UtcNow.AddHours(8).AddMinutes(1));
        }

        [Theory]
        [InlineData("ingeniero@civix.test", "ClaveIncorrecta")]
        [InlineData("noexiste@civix.test", "Clave123!")]
        public async Task Login_ConCredencialesInvalidas_DevuelveNull(string correo, string password)
        {
            var respuesta = await Servicio().LoginAsync(new LoginDto { Correo = correo, Password = password });

            Assert.Null(respuesta);
        }

        [Fact]
        public async Task Login_DeUnUsuarioDesactivado_DevuelveNull()
        {
            using (var ctx = _bd.NuevoContexto())
            {
                var usuario = await ctx.Usuarios.SingleAsync(u => u.Id == IngenieroId);
                usuario.Activo = false;
                await ctx.SaveChangesAsync();
            }

            var respuesta = await Servicio().LoginAsync(new LoginDto { Correo = "ingeniero@civix.test", Password = "Clave123!" });

            Assert.Null(respuesta);
        }

        [Fact]
        public async Task RegistroPublico_CreaLaCuentaConRolClienteAunqueSePidaOtroRol()
        {
            var resultado = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Nuevo Cliente",
                Correo = "nuevo@civix.test",
                Password = "OtraClave456!",
                RolId = RolesSistema.AdministradorId,
                TipoDocumento = DocumentoIdentidad.Cedula,
                NumeroDocumento = "1020304050"
            }, solicitadoPorAdministrador: false);

            Assert.NotNull(resultado.Datos);
            Assert.Equal(new[] { RolesSistema.Cliente }, resultado.Datos!.Roles);
        }

        [Fact]
        public async Task Registro_GuardaLaContrasenaComoHashYNoEnTextoPlano()
        {
            await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Nuevo Cliente",
                Correo = "nuevo@civix.test",
                Password = "OtraClave456!",
                TipoDocumento = DocumentoIdentidad.Cedula,
                NumeroDocumento = "1020304050"
            }, solicitadoPorAdministrador: false);

            using var ctx = _bd.NuevoContexto();
            var usuario = await ctx.Usuarios.SingleAsync(u => u.Correo == "nuevo@civix.test");

            Assert.NotEqual("OtraClave456!", usuario.PasswordHash);
            Assert.DoesNotContain("OtraClave456!", usuario.PasswordHash);
            Assert.NotEqual(PasswordVerificationResult.Failed,
                new PasswordHasher<Usuario>().VerifyHashedPassword(usuario, usuario.PasswordHash, "OtraClave456!"));
        }

        [Fact]
        public async Task Registro_ConCorreoYaRegistrado_EsConflicto()
        {
            var resultado = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Repetido",
                Correo = "CLIENTE@civix.test",
                Password = "OtraClave456!"
            }, solicitadoPorAdministrador: false);

            Assert.True(resultado.EsConflicto);
            Assert.Null(resultado.Datos);
        }

        [Fact]
        public async Task RegistroPublico_SinDocumento_SeRechaza()
        {
            var resultado = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Sin Documento",
                Correo = "sindocumento@civix.test",
                Password = "OtraClave456!"
            }, solicitadoPorAdministrador: false);

            Assert.Null(resultado.Datos);
            Assert.False(resultado.EsConflicto);
            Assert.Contains("documento", resultado.Error!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task RegistroPublico_ConDocumentoYaRegistrado_EsConflicto()
        {
            var primero = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Primera Persona",
                Correo = "primera@civix.test",
                Password = "OtraClave456!",
                TipoDocumento = DocumentoIdentidad.Cedula,
                NumeroDocumento = "1020304050"
            }, solicitadoPorAdministrador: false);
            Assert.NotNull(primero.Datos);

            var repetido = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Segunda Persona",
                Correo = "segunda@civix.test",
                Password = "OtraClave456!",
                TipoDocumento = DocumentoIdentidad.Cedula,
                NumeroDocumento = "1.020.304.050"
            }, solicitadoPorAdministrador: false);

            Assert.True(repetido.EsConflicto);
            Assert.Null(repetido.Datos);
        }

        [Fact]
        public async Task RegistroPublico_GuardaElNitConSuDigitoDeVerificacion()
        {
            var resultado = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Constructora Ejemplo",
                Correo = "constructora@civix.test",
                Password = "OtraClave456!",
                TipoDocumento = "nit",
                NumeroDocumento = "900123456"
            }, solicitadoPorAdministrador: false);

            Assert.NotNull(resultado.Datos);

            using var ctx = _bd.NuevoContexto();
            var usuario = await ctx.Usuarios.SingleAsync(u => u.Correo == "constructora@civix.test");
            Assert.Equal(DocumentoIdentidad.Nit, usuario.TipoDocumento);
            Assert.Equal("900123456-8", usuario.NumeroDocumento);
        }

        [Fact]
        public async Task RegistroPorAdministrador_SinDocumento_EsValido()
        {
            var resultado = await Servicio().RegistrarAsync(new RegisterDto
            {
                Nombre = "Ingeniero Nuevo",
                Correo = "ingeniero.nuevo@civix.test",
                Password = "OtraClave456!",
                RolId = RolesSistema.IngenieroId
            }, solicitadoPorAdministrador: true);

            Assert.NotNull(resultado.Datos);
        }
    }
}
