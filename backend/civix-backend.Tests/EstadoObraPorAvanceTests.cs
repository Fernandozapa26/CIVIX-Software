using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using civix_backend.Controllers;
using civix_backend.Data;
using civix_backend.DTOs.Avances;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>
    /// Avance acumulado de la obra (suma de lo que aporta cada avance, tope 100 %) y regla:
    /// al llegar al 100 % la obra pasa automáticamente a "Finalizada".
    /// </summary>
    public class EstadoObraPorAvanceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        // ---- Regla ----

        [Fact]
        public void AlLlegarAl100_LaObraQuedaFinalizada()
        {
            var obra = new Obra { Estado = "En ejecución", Avance = 80 };

            EstadoObraPorAvance.Aplicar(obra, 100);

            Assert.Equal(100, obra.Avance);
            Assert.Equal("Finalizada", obra.Estado);
        }

        [Fact]
        public void SiBajaDel100_UnaObraFinalizadaVuelveAEjecucion()
        {
            var obra = new Obra { Estado = "Finalizada", Avance = 100 };

            EstadoObraPorAvance.Aplicar(obra, 90);

            Assert.Equal("En ejecución", obra.Estado);
        }

        [Fact]
        public void PorDebajoDel100_NoCambiaElEstadoElegidoPorElUsuario()
        {
            var pausada = new Obra { Estado = "Pausada", Avance = 40 };
            EstadoObraPorAvance.Aplicar(pausada, 60);
            Assert.Equal("Pausada", pausada.Estado);

            // Una obra marcada a mano como Finalizada antes del 100 % se respeta.
            var cerradaAMano = new Obra { Estado = "Finalizada", Avance = 70 };
            EstadoObraPorAvance.Aplicar(cerradaAMano, 75);
            Assert.Equal("Finalizada", cerradaAMano.Estado);
        }

        // ---- De punta a punta con AvancesController ----

        private sealed class AmbientePrueba : IWebHostEnvironment
        {
            public string WebRootPath { get; set; } = Path.GetTempPath();
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string ApplicationName { get; set; } = "civix-backend.Tests";
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
            public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "civix-pruebas");
            public string EnvironmentName { get; set; } = "Testing";
        }

        private AvancesController Controlador(CivixDbContext ctx) =>
            new(ctx, new AccesoObrasService(ctx), new ImagenesAvanceService(new AmbientePrueba()))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = Admin } }
            };

        private static GuardarAvanceDto Avance(int obraId, decimal porcentaje, int dia) => new()
        {
            ObraId = obraId,
            Fecha = new DateTime(2026, 12, dia),
            Descripcion = $"Avance al {porcentaje} %",
            PorcentajeAvance = porcentaje
        };

        private int ObraEnEjecucion()
        {
            using var ctx = _bd.NuevoContexto();
            var obra = new Obra { Nombre = "Casa de prueba", Estado = "En ejecución", FechaCreacion = DateTime.Now };
            ctx.Obras.Add(obra);
            ctx.SaveChanges();
            return obra.Id;
        }

        private async Task<ActionResult<AvanceDto>> Crear(int obraId, decimal porcentaje, int dia)
        {
            using var ctx = _bd.NuevoContexto();
            return await Controlador(ctx).CrearAvance(Avance(obraId, porcentaje, dia));
        }

        private async Task<Obra> LeerObra(int obraId)
        {
            using var ctx = _bd.NuevoContexto();
            return await ctx.Obras.AsNoTracking().SingleAsync(o => o.Id == obraId);
        }

        [Fact]
        public async Task LosAvancesDeLaMismaObraSeAcumulan()
        {
            var obraId = ObraEnEjecucion();

            await Crear(obraId, 10, 1);
            await Crear(obraId, 20, 2);
            await Crear(obraId, 5.5m, 3);

            Assert.Equal(36, (await LeerObra(obraId)).Avance);   // 35,5 redondeado
        }

        [Fact]
        public async Task UnAvanceQuePasaDel100_SeRechazaConElMaximoDisponible()
        {
            var obraId = ObraEnEjecucion();
            await Crear(obraId, 70, 1);

            var resultado = await Crear(obraId, 40, 2);

            var rechazo = Assert.IsType<BadRequestObjectResult>(resultado.Result);
            Assert.Contains("puede aportar como máximo 30 %", rechazo.Value!.ToString());
            Assert.Equal(70, (await LeerObra(obraId)).Avance);
        }

        [Fact]
        public async Task AlEditarUnAvance_NoSeCuentaSuPorcentajeAnterior()
        {
            var obraId = ObraEnEjecucion();
            await Crear(obraId, 30, 1);
            var segundo = (AvanceDto)((CreatedAtActionResult)(await Crear(obraId, 50, 2)).Result!).Value!;

            // 30 + 70 = 100: se permite aunque antes este avance aportaba 50.
            using (var ctx = _bd.NuevoContexto())
            {
                var editado = await Controlador(ctx).ActualizarAvance(segundo.Id, Avance(obraId, 70, 2));
                Assert.IsType<NoContentResult>(editado);
            }

            var obra = await LeerObra(obraId);
            Assert.Equal(100, obra.Avance);
            Assert.Equal("Finalizada", obra.Estado);
        }

        [Fact]
        public async Task AlCompletarEl100_LaObraSeFinaliza_YEliminarElUltimoLaDevuelveAEjecucion()
        {
            var obraId = ObraEnEjecucion();
            await Crear(obraId, 60, 1);
            var ultimo = (AvanceDto)((CreatedAtActionResult)(await Crear(obraId, 40, 2)).Result!).Value!;

            var obra = await LeerObra(obraId);
            Assert.Equal(100, obra.Avance);
            Assert.Equal("Finalizada", obra.Estado);

            using (var ctx = _bd.NuevoContexto())
                await Controlador(ctx).EliminarAvance(ultimo.Id);

            obra = await LeerObra(obraId);
            Assert.Equal(60, obra.Avance);
            Assert.Equal("En ejecución", obra.Estado);
        }

        [Fact]
        public async Task UnaObraArchivadaNoRecibeAvances()
        {
            var obraId = ObraEnEjecucion();
            using (var ctx = _bd.NuevoContexto())
            {
                var obra = await ctx.Obras.SingleAsync(o => o.Id == obraId);
                obra.Archivada = true;
                await ctx.SaveChangesAsync();
            }

            var resultado = await Crear(obraId, 10, 1);

            var rechazo = Assert.IsType<BadRequestObjectResult>(resultado.Result);
            Assert.Contains("archivada", rechazo.Value!.ToString());
        }
    }
}
