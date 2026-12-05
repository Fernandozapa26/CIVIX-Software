using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using civix_backend.DTOs.Cotizaciones;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>RF-008, RF-009 y RF-015 (CP-016 a CP-018); reglas RN-003, RN-004 y RN-007.</summary>
    public class CotizacionesServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        private CotizacionesService Servicio()
        {
            var ctx = _bd.NuevoContexto();
            return new CotizacionesService(ctx, new ObrasService(ctx, new AccesoObrasService(ctx)));
        }

        private static GuardarCotizacionDto NuevaCotizacion(int clienteId = ClienteId) => new()
        {
            NombreProyecto = "Casa de prueba",
            ClienteId = clienteId,
            Fecha = new DateTime(2026, 12, 4),
            Ubicacion = "Medellín",
            Items =
            {
                new ItemCotizacionDto { Concepto = "Cemento", Cantidad = 2, PrecioUnitario = 10.50m },
                new ItemCotizacionDto { Concepto = "Arena", Cantidad = 3, PrecioUnitario = 4.25m }
            }
        };

        [Fact]
        public async Task Crear_CalculaElTotalYAsignaNumeroConsecutivoEnBorrador()
        {
            var servicio = Servicio();

            var primera = await servicio.CrearAsync(Ingeniero, NuevaCotizacion());
            var segunda = await servicio.CrearAsync(Ingeniero, NuevaCotizacion());

            Assert.True(primera.Exito, primera.Mensaje);
            Assert.Equal(33.75m, primera.Dato!.Total);              // 2 × 10,50 + 3 × 4,25
            Assert.Equal("COT-2026-0001", primera.Dato.Numero);
            Assert.Equal("COT-2026-0002", segunda.Dato!.Numero);
            Assert.Equal(EstadosCotizacion.Borrador, primera.Dato.Estado);
            Assert.Equal(2, primera.Dato.CantidadItems);
        }

        [Fact]
        public async Task Crear_SinItems_EsInvalido()
        {
            var servicio = Servicio();
            var dto = NuevaCotizacion();
            dto.Items.Clear();

            var resultado = await servicio.CrearAsync(Ingeniero, dto);

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("Agrega al menos un ítem a la cotización.", resultado.Mensaje);
        }

        [Fact]
        public async Task Crear_ConClienteQueNoTieneRolCliente_EsInvalido()
        {
            var servicio = Servicio();

            var resultado = await servicio.CrearAsync(Ingeniero, NuevaCotizacion(clienteId: OtroIngenieroId));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task Ingeniero_NoPuedeVerLaCotizacionDeOtroIngeniero()
        {
            var servicio = Servicio();
            var creada = await servicio.CrearAsync(Ingeniero, NuevaCotizacion());

            var resultado = await servicio.ObtenerAsync(OtroIngeniero, creada.Dato!.Id);
            var listado = await servicio.ListarAsync(OtroIngeniero, null);

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
            Assert.Empty(listado);
            Assert.Single(await servicio.ListarAsync(Admin, null));
        }

        [Fact]
        public async Task Aprobar_CreaLaObraEnPlaneacionConPresupuestoIgualAlTotalYSusAsignaciones()
        {
            var servicio = Servicio();
            var creada = await servicio.CrearAsync(Ingeniero, NuevaCotizacion());

            var resultado = await servicio.AprobarAsync(Admin, creada.Dato!.Id,
                new AprobarCotizacionDto { ResponsableId = IngenieroId });

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(EstadosCotizacion.Aprobada, resultado.Dato!.Estado);
            Assert.NotNull(resultado.Dato.ObraId);

            using var verificacion = _bd.NuevoContexto();
            var obra = await verificacion.Obras.SingleAsync();
            Assert.Equal(resultado.Dato.ObraId, obra.Id);
            Assert.Equal("En planeación", obra.Estado);
            Assert.Equal(33.75m, obra.Presupuesto);
            Assert.Equal("Casa de prueba", obra.Nombre);

            var asignados = await verificacion.ObraUsuarios
                .Where(ou => ou.ObraId == obra.Id && ou.Activo)
                .Select(ou => ou.UsuarioId)
                .OrderBy(id => id)
                .ToListAsync();
            Assert.Equal(new[] { IngenieroId, ClienteId }, asignados);
        }

        [Fact]
        public async Task Aprobar_UnaCotizacionQueNoEstaEnBorrador_EsInvalidoYNoCreaObra()
        {
            var servicio = Servicio();
            var creada = await servicio.CrearAsync(Ingeniero, NuevaCotizacion());
            await servicio.RechazarAsync(Admin, creada.Dato!.Id);

            var resultado = await servicio.AprobarAsync(Admin, creada.Dato.Id,
                new AprobarCotizacionDto { ResponsableId = IngenieroId });

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("Solo se puede aprobar una cotización en Borrador.", resultado.Mensaje);

            using var verificacion = _bd.NuevoContexto();
            Assert.False(await verificacion.Obras.AnyAsync());
        }

        [Fact]
        public async Task Anular_UnaCotizacionAprobada_EsInvalido()
        {
            var servicio = Servicio();
            var creada = await servicio.CrearAsync(Ingeniero, NuevaCotizacion());
            await servicio.AprobarAsync(Admin, creada.Dato!.Id, new AprobarCotizacionDto { ResponsableId = IngenieroId });

            var resultado = await servicio.AnularAsync(Admin, creada.Dato.Id);

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }
    }
}
