using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using civix_backend.Controllers;
using civix_backend.Models;

namespace civix_backend.Tests
{
    /// <summary>
    /// RF-002 y RN-011: los roles que exige cada controlador (CP-007, CP-008 y CP-018).
    /// Si alguien quita o cambia un [Authorize], estas pruebas fallan.
    /// </summary>
    public class PermisosControladoresTests
    {
        private static string? RolesDe(MemberInfo miembro) =>
            miembro.GetCustomAttributes<AuthorizeAttribute>(inherit: true).SingleOrDefault()?.Roles;

        [Theory]
        [InlineData(nameof(CotizacionesController.Aprobar))]
        [InlineData(nameof(CotizacionesController.Rechazar))]
        public void SoloElAdministradorApruebaORechazaCotizaciones(string accion)
        {
            var metodo = typeof(CotizacionesController).GetMethod(accion)!;

            Assert.Equal(RolesSistema.Administrador, RolesDe(metodo));
        }

        [Fact]
        public void CotizacionesEsSoloParaAdministradorEIngeniero()
        {
            Assert.Equal(RolesSistema.Gestion, RolesDe(typeof(CotizacionesController)));
        }

        [Fact]
        public void ElResumenFinancieroDeMaterialesEsSoloParaAdministradorEIngeniero()
        {
            // El cliente no ve presupuesto, ejecutado ni saldo de la obra.
            Assert.Equal(RolesSistema.Gestion, RolesDe(typeof(ObraMaterialesController)));
            Assert.Null(RolesDe(typeof(ObraMaterialesController).GetMethod(nameof(ObraMaterialesController.ResumenFinanciero))!));
        }

        [Fact]
        public void LasFinanzasDeLaObraSonSoloParaAdministradorEIngeniero()
        {
            // El cliente no ve gastos, pagos ni márgenes de la obra.
            Assert.Equal(RolesSistema.Gestion, RolesDe(typeof(FinanzasController)));
        }

        [Fact]
        public void LaAuditoriaEsSoloParaElAdministrador()
        {
            Assert.Equal(RolesSistema.Administrador, RolesDe(typeof(AuditoriaController)));
        }

        [Fact]
        public void SoloElAdministradorCambiaLosParametrosTributarios()
        {
            Assert.Equal(RolesSistema.Gestion, RolesDe(typeof(ParametrosTributariosController)));
            Assert.Equal(RolesSistema.Administrador,
                RolesDe(typeof(ParametrosTributariosController).GetMethod(nameof(ParametrosTributariosController.Actualizar))!));
        }

        [Fact]
        public void UsuariosEsSoloParaElAdministrador()
        {
            Assert.Equal(RolesSistema.Administrador, RolesDe(typeof(UsuariosController)));
        }

        [Fact]
        public void TodosLosControladoresDeNegocioExigenAutenticacion()
        {
            // Los únicos controladores públicos son el de autenticación, el formulario de
            // contacto de la landing (visitantes sin sesión, con límite de envíos por IP)
            // y el de ejemplo de la plantilla.
            var publicos = new[] { "AuthController", "ContactoController", "WeatherForecastController" };

            var sinAutorizacion = typeof(CotizacionesController).Assembly.GetTypes()
                .Where(t => t.Name.EndsWith("Controller") && !t.IsAbstract && !publicos.Contains(t.Name))
                .Where(t => !t.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any())
                .Select(t => t.Name)
                .ToList();

            Assert.Empty(sinAutorizacion);
        }
    }
}
