using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using civix_backend.DTOs.ObraMateriales;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>RF-006, RF-007 y RF-016 (CP-014 y CP-015); reglas RN-002 y RN-006; control financiero de materiales.</summary>
    public class ObraMaterialesServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();
        private readonly int _obraId;
        private readonly int _materialId;

        public ObraMaterialesServiceTests()
        {
            using var ctx = _bd.NuevoContexto();
            var obra = new Obra { Nombre = "Obra con bodega", Estado = "En ejecución", FechaCreacion = DateTime.Now };
            var material = new Material { Nombre = "Cemento gris", UnidadMedida = "bulto", Activo = true };
            ctx.Obras.Add(obra);
            ctx.Materiales.Add(material);
            ctx.SaveChanges();

            // El Ingeniero tiene acceso a la obra; el otro ingeniero no.
            ctx.ObraUsuarios.Add(new ObraUsuario
            {
                ObraId = obra.Id, UsuarioId = IngenieroId, FechaAsignacion = DateTime.Now, Activo = true
            });
            ctx.SaveChanges();

            _obraId = obra.Id;
            _materialId = material.Id;
        }

        public void Dispose() => _bd.Dispose();

        private ObraMaterialesService Servicio()
        {
            var ctx = _bd.NuevoContexto();
            return new ObraMaterialesService(ctx, new AccesoObrasService(ctx));
        }

        private async Task<ObraMaterialDto> RegistrarMaterial(decimal cantidad, string estado)
        {
            var resultado = await Servicio().RegistrarAsync(Ingeniero, _obraId,
                new RegistrarObraMaterialDto { MaterialId = _materialId, Cantidad = cantidad, Estado = estado });
            Assert.True(resultado.Exito, resultado.Mensaje);
            return resultado.Dato!;
        }

        private RegistrarRetiroDto Retiro(int obraMaterialId, decimal cantidad) => new()
        {
            ObraMaterialId = obraMaterialId,
            Cantidad = cantidad,
            RetiradoPor = "Maestro de obra",
            ObraDestinoId = _obraId
        };

        [Fact]
        public async Task Registrar_DejaElMaterialAsociadoALaObraConTodoDisponible()
        {
            var material = await RegistrarMaterial(10, EstadosMaterial.EnBodega);

            Assert.Equal(_obraId, material.ObraId);
            Assert.Equal(EstadosMaterial.EnBodega, material.Estado);
            Assert.Equal(10m, material.CantidadDisponible);
        }

        [Fact]
        public async Task Registrar_ConEstadoRetirado_EsInvalido()
        {
            var resultado = await Servicio().RegistrarAsync(Ingeniero, _obraId,
                new RegistrarObraMaterialDto { MaterialId = _materialId, Cantidad = 5, Estado = EstadosMaterial.Retirado });

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task Retiro_MayorAlDisponible_SeRechaza()
        {
            var material = await RegistrarMaterial(10, EstadosMaterial.EnBodega);

            var resultado = await Servicio().RegistrarRetiroAsync(Ingeniero, Retiro(material.Id, 12));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("Solo hay 10 disponibles en bodega.", resultado.Mensaje);

            using var verificacion = _bd.NuevoContexto();
            Assert.False(await verificacion.RetirosMaterial.AnyAsync());
        }

        [Fact]
        public async Task Retiro_Parcial_DescuentaElDisponibleYConservaElEstado()
        {
            var material = await RegistrarMaterial(10, EstadosMaterial.EnBodega);

            var resultado = await Servicio().RegistrarRetiroAsync(Ingeniero, Retiro(material.Id, 4));

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(6m, resultado.Dato!.CantidadDisponible);
            Assert.Equal(EstadosMaterial.EnBodega, resultado.Dato.Estado);
            Assert.Equal(1, resultado.Dato.TotalRetiros);
        }

        [Fact]
        public async Task Retiro_DeTodoLoDisponible_CambiaElEstadoARetirado()
        {
            var material = await RegistrarMaterial(10, EstadosMaterial.EnBodega);
            await Servicio().RegistrarRetiroAsync(Ingeniero, Retiro(material.Id, 4));

            var resultado = await Servicio().RegistrarRetiroAsync(Ingeniero, Retiro(material.Id, 6));

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(0m, resultado.Dato!.CantidadDisponible);
            Assert.Equal(EstadosMaterial.Retirado, resultado.Dato.Estado);
        }

        [Fact]
        public async Task Retiro_DeMaterialPedido_SeRechaza()
        {
            var material = await RegistrarMaterial(10, EstadosMaterial.Pedido);

            var resultado = await Servicio().RegistrarRetiroAsync(Ingeniero, Retiro(material.Id, 1));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("Solo se puede retirar material que esté \"En bodega\".", resultado.Mensaje);
        }

        // ---------- Control financiero ----------

        /// <summary>Fija el presupuesto de la obra y el precio de catálogo del material de la prueba.</summary>
        private void PrepararPresupuesto(decimal presupuesto, decimal precioCatalogo)
        {
            using var ctx = _bd.NuevoContexto();
            ctx.Obras.Single(o => o.Id == _obraId).Presupuesto = presupuesto;
            ctx.Materiales.Single(m => m.Id == _materialId).PrecioUnitario = precioCatalogo;
            ctx.SaveChanges();
        }

        [Fact]
        public async Task Registrar_SinPrecio_UsaElPrecioDelCatalogoYCalculaElCosto()
        {
            PrepararPresupuesto(1_000_000m, 32_000m);

            var material = await RegistrarMaterial(10, EstadosMaterial.Pedido);

            Assert.Equal(32_000m, material.PrecioUnitario);
            Assert.Equal(320_000m, material.CostoTotal);
            Assert.Null(material.AdvertenciaPresupuesto);
        }

        [Fact]
        public async Task Registrar_ConPrecio_UsaElPrecioIndicado()
        {
            PrepararPresupuesto(1_000_000m, 32_000m);

            var resultado = await Servicio().RegistrarAsync(Ingeniero, _obraId, new RegistrarObraMaterialDto
            {
                MaterialId = _materialId, Cantidad = 10, Estado = EstadosMaterial.EnBodega, PrecioUnitario = 30_500m
            });

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(30_500m, resultado.Dato!.PrecioUnitario);
            Assert.Equal(305_000m, resultado.Dato.CostoTotal);
        }

        [Fact]
        public async Task ResumenFinanciero_RestaDelPresupuestoTodosLosMaterialesDesdeQueSePiden()
        {
            PrepararPresupuesto(1_000_000m, 20_000m);
            await RegistrarMaterial(10, EstadosMaterial.Pedido);
            await RegistrarMaterial(5, EstadosMaterial.EnBodega);

            var resultado = await Servicio().ObtenerResumenFinancieroAsync(Ingeniero, _obraId);

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(1_000_000m, resultado.Dato!.Presupuesto);
            Assert.Equal(300_000m, resultado.Dato.Ejecutado);
            Assert.Equal(700_000m, resultado.Dato.Saldo);
            Assert.Equal(30m, resultado.Dato.PorcentajeEjecutado);
            Assert.False(resultado.Dato.Excedido);
        }

        [Fact]
        public async Task Registrar_QueSuperaElPresupuesto_SeGuardaConAdvertencia()
        {
            PrepararPresupuesto(100_000m, 20_000m);

            var material = await RegistrarMaterial(10, EstadosMaterial.Pedido);

            Assert.Equal("Atención: con este material, los costos de la obra superan su presupuesto en $ 100.000.",
                material.AdvertenciaPresupuesto);

            var resumen = await Servicio().ObtenerResumenFinancieroAsync(Ingeniero, _obraId);
            Assert.Equal(-100_000m, resumen.Dato!.Saldo);
            Assert.True(resumen.Dato.Excedido);
        }

        [Fact]
        public async Task Actualizar_ElPrecio_RecalculaElCostoYElSaldo()
        {
            PrepararPresupuesto(1_000_000m, 20_000m);
            var material = await RegistrarMaterial(10, EstadosMaterial.Pedido);

            var resultado = await Servicio().ActualizarAsync(Ingeniero, _obraId, material.Id, new ActualizarObraMaterialDto
            {
                Cantidad = 10, Estado = EstadosMaterial.Pedido, PrecioUnitario = 25_000m
            });

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(250_000m, resultado.Dato!.CostoTotal);

            var resumen = await Servicio().ObtenerResumenFinancieroAsync(Ingeniero, _obraId);
            Assert.Equal(750_000m, resumen.Dato!.Saldo);
        }

        [Fact]
        public async Task CambiarElPrecioDelCatalogo_NoAlteraLosCostosYaRegistrados()
        {
            PrepararPresupuesto(1_000_000m, 20_000m);
            await RegistrarMaterial(10, EstadosMaterial.Pedido);

            PrepararPresupuesto(1_000_000m, 50_000m);

            var resumen = await Servicio().ObtenerResumenFinancieroAsync(Ingeniero, _obraId);
            Assert.Equal(200_000m, resumen.Dato!.Ejecutado);
        }

        [Fact]
        public async Task ResumenFinanciero_DeUnaObraNoAsignada_EsProhibido()
        {
            var resultado = await Servicio().ObtenerResumenFinancieroAsync(OtroIngeniero, _obraId);

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
        }

        [Fact]
        public async Task Retiro_EnUnaObraNoAsignada_EsProhibido()
        {
            var material = await RegistrarMaterial(10, EstadosMaterial.EnBodega);

            var resultado = await Servicio().RegistrarRetiroAsync(OtroIngeniero, Retiro(material.Id, 1));

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
        }
    }
}
