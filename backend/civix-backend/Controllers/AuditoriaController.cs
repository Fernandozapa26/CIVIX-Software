using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using civix_backend.Data;
using civix_backend.DTOs.Auditoria;
using civix_backend.Models;

namespace civix_backend.Controllers
{
    /// <summary>
    /// Consulta de la auditoría (solo Administrador): quién creó, modificó o eliminó qué y cuándo.
    /// Es de solo lectura: no hay endpoints para editar ni borrar registros de auditoría.
    /// </summary>
    [ApiController]
    [Route("api/auditoria")]
    [Authorize(Roles = RolesSistema.Administrador)]
    public class AuditoriaController : ControllerBase
    {
        private const int TamanoMaximo = 100;

        private readonly CivixDbContext _context;

        public AuditoriaController(CivixDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// GET /api/auditoria?entidad=Obra&amp;accion=Modificar&amp;texto=…&amp;desde=2026-12-01&amp;hasta=2026-12-31&amp;pagina=1&amp;tamano=50
        /// Ordenado del más reciente al más antiguo.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] string? entidad,
            [FromQuery] string? accion,
            [FromQuery] string? texto,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            pagina = Math.Max(1, pagina);
            tamano = Math.Clamp(tamano, 1, TamanoMaximo);

            var consulta = _context.Auditoria.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(entidad))
                consulta = consulta.Where(a => a.Entidad == entidad);

            if (!string.IsNullOrWhiteSpace(accion))
                consulta = consulta.Where(a => a.Accion == accion);

            if (!string.IsNullOrWhiteSpace(texto))
            {
                var buscado = texto.Trim();
                consulta = consulta.Where(a =>
                    (a.UsuarioNombre != null && a.UsuarioNombre.Contains(buscado)) ||
                    (a.Detalle != null && a.Detalle.Contains(buscado)) ||
                    a.EntidadId == buscado);
            }

            if (desde.HasValue)
                consulta = consulta.Where(a => a.Fecha >= desde.Value.Date);

            if (hasta.HasValue)
                consulta = consulta.Where(a => a.Fecha < hasta.Value.Date.AddDays(1));

            var total = await consulta.CountAsync();

            var registros = await consulta
                .OrderByDescending(a => a.Id)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(a => new RegistroAuditoriaDto
                {
                    Id = a.Id,
                    Fecha = a.Fecha,
                    UsuarioId = a.UsuarioId,
                    UsuarioNombre = a.UsuarioNombre,
                    Accion = a.Accion,
                    Entidad = a.Entidad,
                    EntidadId = a.EntidadId,
                    Detalle = a.Detalle,
                    DireccionIp = a.DireccionIp
                })
                .ToListAsync();

            var entidades = await _context.Auditoria
                .AsNoTracking()
                .Select(a => a.Entidad)
                .Distinct()
                .OrderBy(e => e)
                .ToListAsync();

            return Ok(new PaginaAuditoriaDto
            {
                Registros = registros,
                Pagina = pagina,
                TamanoPagina = tamano,
                Total = total,
                Entidades = entidades
            });
        }
    }
}
