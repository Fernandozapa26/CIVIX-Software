using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using civix_backend.Configuration;
using civix_backend.Data;
using civix_backend.DTOs.Auth;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;

namespace civix_backend.Tests
{
    /// <summary>
    /// Verificación del correo con código: el registro público no entra hasta confirmar el correo,
    /// el código vence, tiene intentos limitados y no se guarda en texto plano.
    /// </summary>
    public class VerificacionCorreoTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();
        private readonly EnviadorFalso _enviador = new();

        private static readonly JwtOptions Jwt = new()
        {
            Key = "clave-de-pruebas-de-civix-con-mas-de-32-caracteres",
            ExpiracionMinutos = 480
        };

        public void Dispose() => _bd.Dispose();

        private AuthService Auth(CivixDbContext ctx) => new(ctx, new PasswordHasher<Usuario>(), Jwt);

        private VerificacionCorreoService Verificacion(CivixDbContext ctx) => new(
            ctx, _enviador, Auth(ctx), Jwt,
            new HostingEnvironment { EnvironmentName = "Development" },
            NullLogger<VerificacionCorreoService>.Instance);

        private async Task RegistrarClienteAsync(string correo = "nueva@empresa.com")
        {
            var ctx = _bd.NuevoContexto();
            var registro = await Auth(ctx).RegistrarAsync(new RegisterDto
            {
                Nombre = "Cliente Nuevo",
                Correo = correo,
                Password = "Clave123!",
                TipoDocumento = DocumentoIdentidad.Cedula,
                NumeroDocumento = "1020304050"
            }, solicitadoPorAdministrador: false);
            Assert.NotNull(registro.Datos);

            await Verificacion(_bd.NuevoContexto()).EnviarCodigoAsync(correo);
        }

        [Fact]
        public async Task RegistroPublico_NoPuedeIniciarSesionHastaVerificarElCorreo()
        {
            await RegistrarClienteAsync();

            var login = await Auth(_bd.NuevoContexto()).IniciarSesionAsync(
                new LoginDto { Correo = "nueva@empresa.com", Password = "Clave123!" });

            Assert.True(login.CorreoSinVerificar);
            Assert.Null(login.Datos);
        }

        [Fact]
        public async Task ConElCodigoCorrecto_SeVerificaYEntra()
        {
            await RegistrarClienteAsync();

            var resultado = await Verificacion(_bd.NuevoContexto()).VerificarAsync("nueva@empresa.com", _enviador.UltimoCodigo!);

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.False(string.IsNullOrEmpty(resultado.Dato!.Token));

            var login = await Auth(_bd.NuevoContexto()).IniciarSesionAsync(
                new LoginDto { Correo = "nueva@empresa.com", Password = "Clave123!" });
            Assert.NotNull(login.Datos);
        }

        [Fact]
        public async Task ElCodigoNoSeGuardaEnTextoPlano()
        {
            await RegistrarClienteAsync();

            using var ctx = _bd.NuevoContexto();
            var usuario = await ctx.Usuarios.SingleAsync(u => u.Correo == "nueva@empresa.com");

            Assert.NotNull(usuario.CodigoVerificacionHash);
            Assert.DoesNotContain(_enviador.UltimoCodigo!, usuario.CodigoVerificacionHash);
        }

        [Fact]
        public async Task DespuesDeCincoCodigosErrados_ElCodigoQuedaBloqueado()
        {
            await RegistrarClienteAsync();
            var correcto = _enviador.UltimoCodigo!;
            var errado = correcto == "000000" ? "111111" : "000000";

            for (var i = 0; i < VerificacionCorreoService.IntentosMaximos; i++)
            {
                var intento = await Verificacion(_bd.NuevoContexto()).VerificarAsync("nueva@empresa.com", errado);
                Assert.False(intento.Exito);
            }

            var conElCorrecto = await Verificacion(_bd.NuevoContexto()).VerificarAsync("nueva@empresa.com", correcto);
            Assert.False(conElCorrecto.Exito);
        }

        [Fact]
        public async Task UnCodigoVencido_NoSirve()
        {
            await RegistrarClienteAsync();

            using (var ctx = _bd.NuevoContexto())
            {
                var usuario = await ctx.Usuarios.SingleAsync(u => u.Correo == "nueva@empresa.com");
                usuario.CodigoVerificacionExpira = DateTime.Now.AddMinutes(-1);
                await ctx.SaveChangesAsync();
            }

            var resultado = await Verificacion(_bd.NuevoContexto()).VerificarAsync("nueva@empresa.com", _enviador.UltimoCodigo!);

            Assert.False(resultado.Exito);
        }

        [Fact]
        public async Task LaCuentaQueCreaUnAdministrador_QuedaVerificada()
        {
            var ctx = _bd.NuevoContexto();
            var registro = await Auth(ctx).RegistrarAsync(new RegisterDto
            {
                Nombre = "Ingeniera Nueva",
                Correo = "ingeniera@empresa.com",
                Password = "Clave123!",
                RolId = RolesSistema.IngenieroId
            }, solicitadoPorAdministrador: true);

            Assert.NotNull(registro.Datos);
            var login = await Auth(_bd.NuevoContexto()).IniciarSesionAsync(
                new LoginDto { Correo = "ingeniera@empresa.com", Password = "Clave123!" });
            Assert.NotNull(login.Datos);
        }

        [Theory]
        [InlineData("alguien@mailinator.com")]
        [InlineData("alguien@yopmail.com")]
        [InlineData("alguien@localhost")]
        public async Task CorreosDesechablesOSinDominioValido_SeRechazan(string correo)
        {
            var registro = await Auth(_bd.NuevoContexto()).RegistrarAsync(new RegisterDto
            {
                Nombre = "Falso",
                Correo = correo,
                Password = "Clave123!"
            }, solicitadoPorAdministrador: false);

            Assert.Null(registro.Datos);
            Assert.False(registro.EsConflicto);
        }

        [Fact]
        public async Task ElRegistroConNitInvalido_SeRechaza()
        {
            var registro = await Auth(_bd.NuevoContexto()).RegistrarAsync(new RegisterDto
            {
                Nombre = "Constructora",
                Correo = "contacto@constructora.co",
                Password = "Clave123!",
                TipoDocumento = DocumentoIdentidad.Nit,
                NumeroDocumento = "900123456-1"
            }, solicitadoPorAdministrador: false);

            Assert.Null(registro.Datos);
        }

        /// <summary>Guarda el último correo enviado en lugar de enviarlo.</summary>
        private sealed class EnviadorFalso : IEnviadorCorreo
        {
            private static readonly Regex CodigoEnAsunto = new(@"(\d{6}) es tu código");

            public string? UltimoCodigo { get; private set; }

            public Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken cancelacion = default)
            {
                var coincidencia = CodigoEnAsunto.Match(asunto);
                if (coincidencia.Success)
                {
                    UltimoCodigo = coincidencia.Groups[1].Value;
                }

                return Task.FromResult(true);
            }
        }
    }
}
