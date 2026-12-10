using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using civix_backend.Data;
using civix_backend.DTOs.Cotizaciones;
using civix_backend.Models;

namespace civix_backend.Services
{
    /// <summary>
    /// Parámetros tributarios con los que se cotiza: IVA, retención en la fuente, UVT y AIU sugerido.
    /// Hay una sola fila (Id = 1). Si todavía no existe, se usan los valores por defecto del modelo.
    /// Solo el Administrador los cambia; cada cotización guarda los porcentajes con los que se calculó,
    /// así un cambio posterior no altera las cotizaciones ya hechas.
    /// </summary>
    public class ParametrosTributariosService
    {
        private readonly CivixDbContext _context;

        public ParametrosTributariosService(CivixDbContext context)
        {
            _context = context;
        }

        /// <summary>Parámetros vigentes (o los valores por defecto si la tabla está vacía).</summary>
        public static async Task<ParametrosTributarios> LeerAsync(CivixDbContext context)
        {
            return await context.ParametrosTributarios.AsNoTracking()
                       .FirstOrDefaultAsync(p => p.Id == ParametrosTributarios.IdUnico)
                   ?? new ParametrosTributarios();
        }

        public async Task<ParametrosTributariosDto> ObtenerAsync()
        {
            var parametros = await LeerAsync(_context);

            string? actualizadoPor = null;
            if (parametros.ActualizadoPorUsuarioId is int usuarioId)
            {
                actualizadoPor = await _context.Usuarios
                    .Where(u => u.Id == usuarioId)
                    .Select(u => u.Nombre)
                    .FirstOrDefaultAsync();
            }

            return ADto(parametros, actualizadoPor);
        }

        public async Task<ResultadoOperacion<ParametrosTributariosDto>> ActualizarAsync(
            ClaimsPrincipal usuario, ParametrosTributariosDto dto)
        {
            var parametros = await _context.ParametrosTributarios
                .FirstOrDefaultAsync(p => p.Id == ParametrosTributarios.IdUnico);

            if (parametros is null)
            {
                parametros = new ParametrosTributarios();
                _context.ParametrosTributarios.Add(parametros);
            }

            parametros.PorcentajeIva = dto.PorcentajeIva;
            parametros.PorcentajeRetencionConstruccion = dto.PorcentajeRetencionConstruccion;
            parametros.ValorUvt = dto.ValorUvt;
            parametros.BaseMinimaRetencionUvt = dto.BaseMinimaRetencionUvt;
            parametros.AdministracionPorDefecto = dto.AdministracionPorDefecto;
            parametros.ImprevistosPorDefecto = dto.ImprevistosPorDefecto;
            parametros.UtilidadPorDefecto = dto.UtilidadPorDefecto;
            parametros.ValidezDiasPorDefecto = dto.ValidezDiasPorDefecto;
            parametros.FechaActualizacion = DateTime.Now;
            parametros.ActualizadoPorUsuarioId = AccesoObrasService.ObtenerUsuarioId(usuario);

            await _context.SaveChangesAsync();

            return ResultadoOperacion<ParametrosTributariosDto>.Ok(await ObtenerAsync());
        }

        private static ParametrosTributariosDto ADto(ParametrosTributarios p, string? actualizadoPor) => new()
        {
            PorcentajeIva = p.PorcentajeIva,
            PorcentajeRetencionConstruccion = p.PorcentajeRetencionConstruccion,
            ValorUvt = p.ValorUvt,
            BaseMinimaRetencionUvt = p.BaseMinimaRetencionUvt,
            AdministracionPorDefecto = p.AdministracionPorDefecto,
            ImprevistosPorDefecto = p.ImprevistosPorDefecto,
            UtilidadPorDefecto = p.UtilidadPorDefecto,
            ValidezDiasPorDefecto = p.ValidezDiasPorDefecto,
            BaseMinimaRetencionPesos = Math.Round(p.ValorUvt * p.BaseMinimaRetencionUvt, 0),
            FechaActualizacion = p.FechaActualizacion,
            ActualizadoPor = actualizadoPor
        };
    }
}
