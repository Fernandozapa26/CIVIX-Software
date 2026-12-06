using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using civix_backend.Data;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;

namespace civix_backend.Tests
{
    /// <summary>Verificación de salud de GET /health (DEP-04).</summary>
    public class BaseDatosHealthCheckTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        [Fact]
        public async Task ConLaBaseDisponible_ReportaHealthy()
        {
            using var ctx = _bd.NuevoContexto();
            var verificacion = new BaseDatosHealthCheck(ctx);

            var resultado = await verificacion.CheckHealthAsync(new HealthCheckContext());

            Assert.Equal(HealthStatus.Healthy, resultado.Status);
        }

        [Fact]
        public async Task SinBaseDisponible_ReportaUnhealthy()
        {
            // Archivo que no existe abierto en solo lectura: la conexión no se puede abrir.
            var opciones = new DbContextOptionsBuilder<CivixDbContext>()
                .UseSqlite($"Data Source={Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db")};Mode=ReadOnly")
                .Options;
            using var ctx = new ContextoPrueba(opciones);
            var verificacion = new BaseDatosHealthCheck(ctx);

            var resultado = await verificacion.CheckHealthAsync(new HealthCheckContext());

            Assert.Equal(HealthStatus.Unhealthy, resultado.Status);
        }
    }
}
