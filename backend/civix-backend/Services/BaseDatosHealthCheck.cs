using Microsoft.Extensions.Diagnostics.HealthChecks;
using civix_backend.Data;

namespace civix_backend.Services
{
    /// <summary>
    /// Verificación de salud de la base de datos para GET /health.
    /// Comprueba que la API puede abrir una conexión con la cadena configurada.
    /// </summary>
    public class BaseDatosHealthCheck : IHealthCheck
    {
        private readonly CivixDbContext _context;

        public BaseDatosHealthCheck(CivixDbContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.Database.CanConnectAsync(cancellationToken)
                    ? HealthCheckResult.Healthy("La base de datos responde.")
                    : HealthCheckResult.Unhealthy("No se pudo conectar con la base de datos.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("No se pudo conectar con la base de datos.", ex);
            }
        }
    }
}
