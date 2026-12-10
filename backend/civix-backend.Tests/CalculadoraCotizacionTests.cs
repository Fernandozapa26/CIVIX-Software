using civix_backend.DTOs.Cotizaciones;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>
    /// Liquidación de cotizaciones con AIU e IVA: base del IVA según el tipo de contrato,
    /// retención en la fuente estimada y presupuesto de costos de la obra al aprobar.
    /// </summary>
    public class CalculadoraCotizacionTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        private static readonly (decimal, decimal)[] ItemsDeUnMillon = { (10m, 100_000m) };

        private static CondicionesCotizacion Condiciones(string tipo, bool retencion = false) => new(
            TipoContrato: tipo,
            PorcentajeAdministracion: 10m,
            PorcentajeImprevistos: 5m,
            PorcentajeUtilidad: 5m,
            PorcentajeIva: 19m,
            PorcentajeRetencion: retencion ? 2m : 0m,
            BaseMinimaRetencion: 523_740m);

        [Fact]
        public void ObraConAiu_ElIvaSeCalculaSoloSobreLaUtilidad()
        {
            var l = CalculadoraCotizacion.Calcular(ItemsDeUnMillon, Condiciones(TiposContrato.ObraConAiu));

            Assert.Equal(1_000_000m, l.CostoDirecto);
            Assert.Equal(100_000m, l.ValorAdministracion);
            Assert.Equal(50_000m, l.ValorImprevistos);
            Assert.Equal(50_000m, l.ValorUtilidad);
            Assert.Equal(1_200_000m, l.SubtotalAntesIva);
            Assert.Equal(50_000m, l.BaseIva);          // la utilidad
            Assert.Equal(9_500m, l.ValorIva);          // 19 % de 50.000
            Assert.Equal(1_209_500m, l.Total);
            Assert.Equal(1_150_000m, l.PresupuestoCostos);
        }

        [Fact]
        public void SuministroOServicio_ElIvaSeCalculaSobreTodoElValorAntesDeIva()
        {
            var l = CalculadoraCotizacion.Calcular(ItemsDeUnMillon, Condiciones(TiposContrato.SuministroOServicio));

            Assert.Equal(1_200_000m, l.BaseIva);
            Assert.Equal(228_000m, l.ValorIva);
            Assert.Equal(1_428_000m, l.Total);
        }

        [Fact]
        public void Retencion_SeEstimaSobreElValorAntesDeIvaYSeRestaDelNeto()
        {
            var l = CalculadoraCotizacion.Calcular(ItemsDeUnMillon, Condiciones(TiposContrato.ObraConAiu, retencion: true));

            Assert.Equal(24_000m, l.ValorRetencion);   // 2 % de 1.200.000
            Assert.Equal(1_185_500m, l.ValorNeto);
        }

        [Fact]
        public void Retencion_NoSePracticaPorDebajoDeLaBaseMinima()
        {
            var l = CalculadoraCotizacion.Calcular(new[] { (1m, 300_000m) }, Condiciones(TiposContrato.ObraConAiu, retencion: true));

            Assert.Equal(0m, l.ValorRetencion);
        }

        [Fact]
        public async Task AprobarUnaCotizacionConAiu_ElPresupuestoDeLaObraEsElDeCostosYElContratoElTotal()
        {
            var ctx = _bd.NuevoContexto();
            var servicio = new CotizacionesService(ctx, new ObrasService(ctx, new AccesoObrasService(ctx)));

            var creada = await servicio.CrearAsync(Admin, new GuardarCotizacionDto
            {
                NombreProyecto = "Casa campestre",
                ClienteId = ClienteId,
                Items = { new ItemCotizacionDto { Concepto = "Obra negra", Cantidad = 10, PrecioUnitario = 100_000m } },
                TipoContrato = TiposContrato.ObraConAiu,
                PorcentajeAdministracion = 10,
                PorcentajeImprevistos = 5,
                PorcentajeUtilidad = 5,
                PorcentajeIva = 19
            });
            Assert.True(creada.Exito, creada.Mensaje);
            Assert.Equal(1_209_500m, creada.Dato!.Total);
            Assert.Equal(9_500m, creada.Dato.ValorIva);

            var aprobada = await servicio.AprobarAsync(Admin, creada.Dato.Id,
                new AprobarCotizacionDto { ResponsableId = IngenieroId });
            Assert.True(aprobada.Exito, aprobada.Mensaje);

            using var verificacion = _bd.NuevoContexto();
            var obra = await verificacion.Obras.SingleAsync(o => o.Id == aprobada.Dato!.ObraId);
            Assert.Equal(1_150_000m, obra.Presupuesto);
        }

        [Fact]
        public async Task TipoDeContratoDesconocido_EsInvalido()
        {
            var ctx = _bd.NuevoContexto();
            var servicio = new CotizacionesService(ctx, new ObrasService(ctx, new AccesoObrasService(ctx)));

            var resultado = await servicio.CrearAsync(Admin, new GuardarCotizacionDto
            {
                NombreProyecto = "X",
                ClienteId = ClienteId,
                Items = { new ItemCotizacionDto { Concepto = "Y", Cantidad = 1, PrecioUnitario = 1 } },
                TipoContrato = "Llave en mano"
            });

            Assert.Equal(400, resultado.CodigoError);
        }
    }
}
