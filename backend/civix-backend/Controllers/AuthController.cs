using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using civix_backend.DTOs.Auth;
using civix_backend.Models;
using civix_backend.Services;

namespace civix_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;
        private readonly AccesoObrasService _accesoObrasService;
        private readonly RecuperacionPasswordService _recuperacionPassword;
        private readonly VerificacionCorreoService _verificacionCorreo;

        /// <summary>Nombre de la política de límite de intentos (definida en Program.cs).</summary>
        public const string PoliticaRecuperacion = "recuperacion-password";

        /// <summary>Política de límite para verificar el correo y reenviar el código.</summary>
        public const string PoliticaVerificacion = "verificacion-correo";

        /// <summary>Código que recibe el frontend cuando la contraseña es correcta pero falta verificar el correo.</summary>
        public const string CodigoCorreoNoVerificado = "CORREO_NO_VERIFICADO";

        public AuthController(
            AuthService authService,
            AccesoObrasService accesoObrasService,
            RecuperacionPasswordService recuperacionPassword,
            VerificacionCorreoService verificacionCorreo)
        {
            _authService = authService;
            _accesoObrasService = accesoObrasService;
            _recuperacionPassword = recuperacionPassword;
            _verificacionCorreo = verificacionCorreo;
        }

        /// <summary>
        /// POST /api/auth/verificar-correo — confirma el correo con el código de 6 dígitos.
        /// Si es correcto, devuelve la sesión (igual que el login).
        /// </summary>
        [HttpPost("verificar-correo")]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaVerificacion)]
        public async Task<IActionResult> VerificarCorreo([FromBody] VerificarCorreoDto dto, CancellationToken cancelacion)
        {
            var resultado = await _verificacionCorreo.VerificarAsync(dto.Correo, dto.Codigo, cancelacion);

            return resultado.Exito
                ? Ok(resultado.Dato)
                : StatusCode(resultado.CodigoError, new { Mensaje = resultado.Mensaje });
        }

        /// <summary>
        /// POST /api/auth/reenviar-codigo — envía un código nuevo. Siempre responde lo mismo,
        /// exista o no la cuenta, para no revelar qué correos están registrados.
        /// </summary>
        [HttpPost("reenviar-codigo")]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaVerificacion)]
        public async Task<IActionResult> ReenviarCodigo([FromBody] SolicitarRecuperacionDto dto, CancellationToken cancelacion)
        {
            await _verificacionCorreo.EnviarCodigoAsync(dto.Correo, cancelacion);

            return Ok(new
            {
                Mensaje = "Si la cuenta está pendiente de verificación, te enviamos un código nuevo. " +
                          "Revisa tu bandeja de entrada y la carpeta de spam."
            });
        }

        /// <summary>
        /// POST /api/auth/olvide-password — envía el enlace de recuperación al correo.
        /// Siempre responde lo mismo, exista o no la cuenta, para no revelar qué correos están registrados.
        /// </summary>
        [HttpPost("olvide-password")]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaRecuperacion)]
        public async Task<IActionResult> OlvidePassword([FromBody] SolicitarRecuperacionDto dto, CancellationToken cancelacion)
        {
            await _recuperacionPassword.SolicitarAsync(dto.Correo, cancelacion);

            return Ok(new
            {
                Mensaje = "Si el correo está registrado, te enviamos un enlace para restablecer la contraseña. " +
                          "Revisa tu bandeja de entrada y la carpeta de spam."
            });
        }

        /// <summary>POST /api/auth/validar-token-recuperacion — indica si el enlace todavía sirve.</summary>
        [HttpPost("validar-token-recuperacion")]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaRecuperacion)]
        public async Task<IActionResult> ValidarTokenRecuperacion([FromBody] ValidarTokenRecuperacionDto dto, CancellationToken cancelacion)
        {
            return await _recuperacionPassword.ValidarAsync(dto.Token, cancelacion)
                ? Ok(new { Valido = true })
                : BadRequest(new { Mensaje = RecuperacionPasswordService.MensajeTokenInvalido });
        }

        /// <summary>POST /api/auth/restablecer-password — guarda la nueva contraseña si el enlace es válido.</summary>
        [HttpPost("restablecer-password")]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaRecuperacion)]
        public async Task<IActionResult> RestablecerPassword([FromBody] RestablecerPasswordDto dto, CancellationToken cancelacion)
        {
            var resultado = await _recuperacionPassword.RestablecerAsync(dto.Token, dto.Password, cancelacion);

            if (!resultado.Exito)
            {
                return StatusCode(resultado.CodigoError, new { Mensaje = resultado.Mensaje });
            }

            return Ok(new { Mensaje = "Tu contraseña se actualizó. Ya puedes iniciar sesión con la nueva contraseña." });
        }

        /// <summary>POST /api/auth/login — devuelve el token si las credenciales son correctas.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var resultado = await _authService.IniciarSesionAsync(dto);

            if (resultado.CorreoSinVerificar)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    Mensaje = "Debes verificar tu correo antes de iniciar sesión. Te enviamos un código.",
                    Codigo = CodigoCorreoNoVerificado,
                    Correo = dto.Correo.Trim().ToLowerInvariant()
                });
            }

            if (resultado.Datos is null)
            {
                return Unauthorized(new { Mensaje = "Correo o contraseña incorrectos." });
            }

            return Ok(resultado.Datos);
        }

        /// <summary>
        /// POST /api/auth/register — registro público (queda como Cliente).
        /// Si la petición trae el token de un Administrador, se respeta el RolId enviado.
        /// </summary>
        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting(PoliticaVerificacion)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto, CancellationToken cancelacion)
        {
            var esAdministrador = User.IsInRole(RolesSistema.Administrador);

            var resultado = await _authService.RegistrarAsync(dto, esAdministrador);

            if (resultado.Datos is null)
            {
                var error = new { Mensaje = resultado.Error };
                return resultado.EsConflicto ? Conflict(error) : BadRequest(error);
            }

            if (!esAdministrador)
            {
                // Registro público: la cuenta queda pendiente hasta que el usuario escriba el código.
                await _verificacionCorreo.EnviarCodigoAsync(resultado.Datos.Correo, cancelacion);

                return StatusCode(StatusCodes.Status201Created, new
                {
                    RequiereVerificacion = true,
                    Correo = resultado.Datos.Correo,
                    Mensaje = "Te enviamos un código de 6 dígitos para verificar tu correo."
                });
            }

            return StatusCode(StatusCodes.Status201Created, resultado.Datos);
        }

        /// <summary>GET /api/auth/me — datos del usuario del token y obras a las que tiene acceso.</summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var obras = await _accesoObrasService.ObtenerObrasPermitidasAsync(User);

            var respuesta = new UsuarioActualDto
            {
                UsuarioId = AccesoObrasService.ObtenerUsuarioId(User) ?? 0,
                Nombre = User.FindFirst(AuthService.ClaimNombre)?.Value ?? string.Empty,
                Correo = User.FindFirst(Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames.Email)?.Value ?? string.Empty,
                Roles = User.FindAll(AuthService.ClaimRol).Select(c => c.Value).ToList(),
                SoloLectura = AccesoObrasService.EsSoloLectura(User),
                TodasLasObras = obras is null,
                ObrasPermitidas = obras ?? new List<int>()
            };

            return Ok(respuesta);
        }
    }
}
