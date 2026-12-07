using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using civix_backend.Configuration;
using civix_backend.DTOs.Contacto;
using civix_backend.Services;

namespace civix_backend.Controllers
{
    /// <summary>
    /// Formulario público de contacto de la landing.
    /// No requiere sesión: cualquier visitante puede escribir y el mensaje
    /// se envía por SMTP al correo configurado en "Contacto:CorreoDestino".
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ContactoController : ControllerBase
    {
        /// <summary>Política de límite de envíos por IP (definida en Program.cs).</summary>
        public const string PoliticaContacto = "contacto";

        private const string DestinoPorDefecto = "civixproyecto@gmail.com";

        private readonly IEnviadorCorreo _enviador;
        private readonly ContactoOptions _contacto;
        private readonly SmtpOptions _smtp;
        private readonly ILogger<ContactoController> _logger;

        public ContactoController(
            IEnviadorCorreo enviador,
            ContactoOptions contacto,
            SmtpOptions smtp,
            ILogger<ContactoController> logger)
        {
            _enviador = enviador;
            _contacto = contacto;
            _smtp = smtp;
            _logger = logger;
        }

        /// <summary>POST /api/contacto — envía el mensaje del visitante a la bandeja de CIVIX.</summary>
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaContacto)]
        public async Task<IActionResult> Enviar([FromBody] ContactoDto dto, CancellationToken cancelacion)
        {
            var destino = string.IsNullOrWhiteSpace(_contacto.CorreoDestino)
                ? DestinoPorDefecto
                : _contacto.CorreoDestino.Trim();

            // Sin credenciales SMTP completas no se puede enviar. Se responde 503 con
            // un mensaje claro en vez de intentar y fallar con un error de autenticación.
            if (!_smtp.EstaConfigurado ||
                string.IsNullOrWhiteSpace(_smtp.Usuario) ||
                string.IsNullOrWhiteSpace(_smtp.Password))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    mensaje = $"El envío de correo todavía no está configurado en el servidor. " +
                              $"Escríbenos directamente a {destino}."
                });
            }

            var nombre = dto.Nombre.Trim();
            var correoVisitante = dto.Correo.Trim();
            var mensaje = dto.Mensaje.Trim();
            var asunto = $"Contacto CIVIX - {SanitizarAsunto(nombre)}";

            try
            {
                var enviado = await _enviador.EnviarAsync(
                    destino,
                    asunto,
                    ConstruirCuerpo(nombre, correoVisitante, mensaje),
                    cancelacion);

                if (!enviado)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        mensaje = $"El envío de correo no está disponible en este momento. " +
                                  $"Escríbenos directamente a {destino}."
                    });
                }

                _logger.LogInformation("Mensaje de contacto enviado a {Destino}.", destino);

                return Ok(new
                {
                    mensaje = "Tu mensaje se envió correctamente. Gracias por escribirnos."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el mensaje de contacto de {Correo}.", correoVisitante);

                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    mensaje = $"No se pudo enviar el mensaje en este momento. " +
                              $"Intenta de nuevo o escríbenos a {destino}."
                });
            }
        }

        private static string ConstruirCuerpo(string nombre, string correoVisitante, string mensaje)
        {
            var nombreSeguro = WebUtility.HtmlEncode(nombre);
            var correoSeguro = WebUtility.HtmlEncode(correoVisitante);
            var mensajeSeguro = WebUtility.HtmlEncode(mensaje)
                .Replace("\r\n", "\n")
                .Replace("\n", "<br />");

            return $@"
<div style=""font-family: Arial, Helvetica, sans-serif; color: #16333a; line-height: 1.5;"">
  <h2 style=""margin: 0 0 16px;"">Nuevo mensaje de contacto - CIVIX</h2>
  <p><strong>Nombre:</strong> {nombreSeguro}</p>
  <p><strong>Correo:</strong> <a href=""mailto:{correoSeguro}"">{correoSeguro}</a></p>
  <p><strong>Mensaje:</strong></p>
  <p>{mensajeSeguro}</p>
  <hr style=""border: none; border-top: 1px solid #d9e3e5; margin: 20px 0;"" />
  <p style=""font-size: 12px; color: #666666;"">Enviado desde el formulario público de CIVIX.</p>
</div>";
        }

        /// <summary>Evita saltos de línea en el asunto (inyección de cabeceras).</summary>
        private static string SanitizarAsunto(string nombre)
        {
            var limpio = nombre.Replace("\r", " ").Replace("\n", " ").Trim();

            return limpio.Length <= 80 ? limpio : limpio[..80];
        }
    }
}
