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
    /// <summary>Regla: al llegar al 100 % de avance la obra pasa automáticamente a "Finalizada".</summary>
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

        [Fact]
        public async Task RegistrarAvanceDel100_FinalizaLaObra_YEliminarloLaDevuelveAEjecucion()
        {
            int obraId;
            using (var ctx = _bd.NuevoContexto())
            {
                var obra = new Obra { Nombre = "Casa de prueba", Estado = "En ejecución", FechaCreacion = DateTime.Now };
                ctx.Obras.Add(obra);
                ctx.SaveChanges();
                obraId = obra.Id;
            }

            using (var ctx = _bd.NuevoContexto())
                await Controlador(ctx).CrearAvance(Avance(obraId, 60, 1));

            int avanceFinalId;
            using (var ctx = _bd.NuevoContexto())
            {
                var creado = await Controlador(ctx).CrearAvance(Avance(obraId, 100, 2));
                avanceFinalId = ((AvanceDto)((CreatedAtActionResult)creado.Result!).Value!).Id;
            }

            using (var ctx = _bd.NuevoContexto())
            {
                var obra = await ctx.Obras.SingleAsync(o => o.Id == obraId);
                Assert.Equal(100, obra.Avance);
                Assert.Equal("Finalizada", obra.Estado);
            }

            using (var ctx = _bd.NuevoContexto())
                await Controlador(ctx).EliminarAvance(avanceFinalId);

            using (var ctx = _bd.NuevoContexto())
            {
                var obra = await ctx.Obras.SingleAsync(o => o.Id == obraId);
                Assert.Equal(60, obra.Avance);
                Assert.Equal("En ejecución", obra.Estado);
            }
        }
    }
}
