using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using civix_backend.DTOs.Obras;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>RF-004, RF-005 y acceso por obra (CP-009 a CP-011); regla RN-008.</summary>
    public class ObrasServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        private ObrasService Servicio()
        {
            var ctx = _bd.NuevoContexto();
            return new ObrasService(ctx, new AccesoObrasService(ctx));
        }

        private static GuardarObraDto NuevaObra(DateTime? inicio = null, DateTime? fin = null) => new()
        {
            Nombre = "Edificio Prueba",
            Ubicacion = "Medellín",
            FechaInicio = inicio ?? new DateTime(2026, 12, 1),
            FechaFinEstimada = fin ?? new DateTime(2027, 3, 1),
            Estado = "En planeación",
            Presupuesto = 1000m,
            ClienteId = ClienteId,
            ResponsableId = IngenieroId
        };

        [Fact]
        public async Task Crear_ConFechaDeFinAnteriorALaDeInicio_EsInvalidoYNoGuardaNada()
        {
            var resultado = await Servicio().CrearAsync(Admin,
                NuevaObra(inicio: new DateTime(2026, 12, 10), fin: new DateTime(2026, 12, 1)));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("La fecha de fin estimada no puede ser anterior a la fecha de inicio.", resultado.Mensaje);

            using var verificacion = _bd.NuevoContexto();
            Assert.False(await verificacion.Obras.AnyAsync());
        }

        [Fact]
        public async Task Crear_AsignaClienteYResponsable()
        {
            var resultado = await Servicio().CrearAsync(Admin, NuevaObra());

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(ClienteId, resultado.Dato!.ClienteId);
            Assert.Equal(IngenieroId, resultado.Dato.ResponsableId);
        }

        [Fact]
        public async Task Crear_ConResponsableQueNoEsIngeniero_EsInvalido()
        {
            var dto = NuevaObra();
            dto.ResponsableId = ClienteId;

            var resultado = await Servicio().CrearAsync(Admin, dto);

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task SoloLosUsuariosAsignadosPuedenConsultarLaObra()
        {
            var obra = (await Servicio().CrearAsync(Admin, NuevaObra())).Dato!;

            Assert.True((await Servicio().ObtenerAsync(Ingeniero, obra.Id)).Exito);
            Assert.True((await Servicio().ObtenerAsync(Cliente, obra.Id)).Exito);
            Assert.Equal(StatusCodes.Status403Forbidden,
                (await Servicio().ObtenerAsync(OtroIngeniero, obra.Id)).CodigoError);
        }

        [Fact]
        public async Task Listar_DevuelveSoloLasObrasAsignadasAlIngeniero()
        {
            await Servicio().CrearAsync(Admin, NuevaObra());
            var otra = NuevaObra();
            otra.Nombre = "Obra de otro ingeniero";
            otra.ResponsableId = OtroIngenieroId;
            await Servicio().CrearAsync(Admin, otra);

            var delIngeniero = await Servicio().ListarAsync(Ingeniero);
            var delAdmin = await Servicio().ListarAsync(Admin);

            Assert.Equal("Edificio Prueba", Assert.Single(delIngeniero).Nombre);
            Assert.Equal(2, delAdmin.Count);
        }

        [Fact]
        public async Task Actualizar_UnaObraNoAsignada_EsProhibido()
        {
            var obra = (await Servicio().CrearAsync(Admin, NuevaObra())).Dato!;

            var resultado = await Servicio().ActualizarAsync(OtroIngeniero, obra.Id, NuevaObra());

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
        }
    }
}
