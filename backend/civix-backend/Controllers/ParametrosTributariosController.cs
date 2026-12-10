using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using civix_backend.DTOs.Cotizaciones;
using civix_backend.Models;
using civix_backend.Services;

namespace civix_backend.Controllers
{
    /// <summary>
    /// Parámetros tributarios para cotizar (IVA, retención en la fuente, UVT y AIU sugerido).
    /// Administrador e Ingeniero los consultan (el formulario de cotización los usa);
    /// solo el Administrador los cambia.
    /// </summary>
    [ApiController]
    [Route("api/parametros-tributarios")]
    [Authorize(Roles = RolesSistema.Gestion)]
    public class ParametrosTributariosController : ControllerBase
    {
        private readonly ParametrosTributariosService _servicio;

        public ParametrosTributariosController(ParametrosTributariosService servicio)
        {
            _servicio = servicio;
        }

        /// <summary>GET /api/parametros-tributarios</summary>
        [HttpGet]
        public async Task<IActionResult> Obtener()
        {
            return Ok(await _servicio.ObtenerAsync());
        }

        /// <summary>PUT /api/parametros-tributarios — solo Administrador.</summary>
        [HttpPut]
        [Authorize(Roles = RolesSistema.Administrador)]
        public async Task<IActionResult> Actualizar([FromBody] ParametrosTributariosDto dto)
        {
            var resultado = await _servicio.ActualizarAsync(User, dto);

            return resultado.Exito
                ? Ok(new { Mensaje = "Parámetros tributarios actualizados.", Datos = resultado.Dato })
                : StatusCode(resultado.CodigoError, new { Mensaje = resultado.Mensaje });
        }
    }
}
