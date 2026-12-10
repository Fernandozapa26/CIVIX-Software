using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using civix_backend.DTOs.Finanzas;
using civix_backend.Models;
using civix_backend.Services;

namespace civix_backend.Controllers
{
    /// <summary>
    /// Control financiero de la obra: resumen (presupuesto, ejecutado, avance físico y cartera),
    /// gastos con soporte y pagos del cliente. Actores: Administrador e Ingeniero.
    /// </summary>
    [ApiController]
    [Route("api/obras/{obraId:int}")]
    [Authorize(Roles = RolesSistema.Gestion)]
    public class FinanzasController : ControllerBase
    {
        private readonly FinanzasService _servicio;
        private readonly SoportesGastoService _soportes;

        public FinanzasController(FinanzasService servicio, SoportesGastoService soportes)
        {
            _servicio = servicio;
            _soportes = soportes;
        }

        /// <summary>GET /api/obras/{obraId}/finanzas — resumen, gastos y pagos de la obra.</summary>
        [HttpGet("finanzas")]
        public async Task<IActionResult> Obtener(int obraId)
        {
            return Responder(await _servicio.ObtenerAsync(User, obraId));
        }

        // ---------- Gastos ----------

        /// <summary>POST /api/obras/{obraId}/gastos — registra un gasto con su número de soporte.</summary>
        [HttpPost("gastos")]
        public async Task<IActionResult> RegistrarGasto(int obraId, [FromBody] GuardarGastoDto dto)
        {
            var resultado = await _servicio.RegistrarGastoAsync(User, obraId, dto);
            if (!resultado.Exito) return Responder(resultado);

            return Ok(new { Mensaje = "Gasto registrado.", Datos = resultado.Dato });
        }

        /// <summary>PUT /api/obras/{obraId}/gastos/{id}.</summary>
        [HttpPut("gastos/{id:int}")]
        public async Task<IActionResult> ActualizarGasto(int obraId, int id, [FromBody] GuardarGastoDto dto)
        {
            var resultado = await _servicio.ActualizarGastoAsync(User, obraId, id, dto);
            if (!resultado.Exito) return Responder(resultado);

            return Ok(new { Mensaje = "Gasto actualizado.", Datos = resultado.Dato });
        }

        /// <summary>DELETE /api/obras/{obraId}/gastos/{id} — también borra el archivo de soporte.</summary>
        [HttpDelete("gastos/{id:int}")]
        public async Task<IActionResult> EliminarGasto(int obraId, int id)
        {
            var resultado = await _servicio.EliminarGastoAsync(User, obraId, id);
            if (!resultado.Exito) return Responder(resultado);

            _soportes.Eliminar(resultado.Dato);
            return Ok(new { Mensaje = "Gasto eliminado." });
        }

        /// <summary>
        /// POST /api/obras/{obraId}/gastos/{id}/soporte — adjunta la factura (PDF, JPG o PNG, máximo 5 MB).
        /// Si el gasto ya tenía un archivo, se reemplaza.
        /// </summary>
        [HttpPost("gastos/{id:int}/soporte")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(SoportesGastoService.TamanoMaximoBytes + 64 * 1024)]
        public async Task<IActionResult> SubirSoporte(int obraId, int id, [FromForm] IFormFile archivo)
        {
            var (nombre, error) = await _soportes.GuardarAsync(archivo);
            if (error is not null) return BadRequest(new { Mensaje = error });

            var resultado = await _servicio.AsignarArchivoSoporteAsync(User, obraId, id, nombre!);
            if (!resultado.Exito)
            {
                // El gasto no se pudo actualizar: no se deja el archivo huérfano.
                _soportes.Eliminar(nombre);
                return Responder(resultado);
            }

            _soportes.Eliminar(resultado.Dato);
            return Ok(new { Mensaje = "Soporte adjuntado." });
        }

        /// <summary>GET /api/obras/{obraId}/gastos/{id}/soporte — descarga el archivo con token y acceso a la obra.</summary>
        [HttpGet("gastos/{id:int}/soporte")]
        public async Task<IActionResult> DescargarSoporte(int obraId, int id)
        {
            var resultado = await _servicio.ObtenerArchivoSoporteAsync(User, obraId, id);
            if (!resultado.Exito) return Responder(resultado);

            var ruta = _soportes.BuscarArchivo(resultado.Dato);
            if (ruta is null)
                return NotFound(new { Mensaje = "El archivo de soporte ya no está disponible en el servidor." });

            return PhysicalFile(ruta, SoportesGastoService.TipoContenido(ruta), $"soporte-gasto-{id}{Path.GetExtension(ruta)}");
        }

        // ---------- Pagos del cliente ----------

        /// <summary>POST /api/obras/{obraId}/pagos — anticipo, abono o pago final del cliente.</summary>
        [HttpPost("pagos")]
        public async Task<IActionResult> RegistrarPago(int obraId, [FromBody] GuardarPagoDto dto)
        {
            var resultado = await _servicio.RegistrarPagoAsync(User, obraId, dto);
            if (!resultado.Exito) return Responder(resultado);

            return Ok(new { Mensaje = "Pago registrado.", Datos = resultado.Dato });
        }

        /// <summary>PUT /api/obras/{obraId}/pagos/{id}.</summary>
        [HttpPut("pagos/{id:int}")]
        public async Task<IActionResult> ActualizarPago(int obraId, int id, [FromBody] GuardarPagoDto dto)
        {
            var resultado = await _servicio.ActualizarPagoAsync(User, obraId, id, dto);
            if (!resultado.Exito) return Responder(resultado);

            return Ok(new { Mensaje = "Pago actualizado.", Datos = resultado.Dato });
        }

        /// <summary>DELETE /api/obras/{obraId}/pagos/{id}.</summary>
        [HttpDelete("pagos/{id:int}")]
        public async Task<IActionResult> EliminarPago(int obraId, int id)
        {
            var resultado = await _servicio.EliminarPagoAsync(User, obraId, id);
            if (!resultado.Exito) return Responder(resultado);

            return Ok(new { Mensaje = "Pago eliminado." });
        }

        private IActionResult Responder<T>(ResultadoOperacion<T> resultado)
        {
            return resultado.Exito
                ? Ok(resultado.Dato)
                : StatusCode(resultado.CodigoError, new { Mensaje = resultado.Mensaje });
        }
    }
}
