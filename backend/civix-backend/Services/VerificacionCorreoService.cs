using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using civix_backend.Configuration;
using civix_backend.Data;
using civix_backend.DTOs.Auth;
using civix_backend.Models;

namespace civix_backend.Services
{
    /// <summary>
    /// Reglas de formato del correo antes de crear una cuenta: dirección válida, dominio con extensión
    /// y que no sea de un servicio de correos desechables. Que el correo exista de verdad y sea de la
    /// persona se comprueba después, con el código de verificación.
    /// </summary>
    public static class ValidacionCorreo
    {
        /// <summary>Dominios de correo temporal más usados para crear cuentas falsas.</summary>
        private static readonly HashSet<string> DominiosDesechables = new(StringComparer.OrdinalIgnoreCase)
        {
            "mailinator.com", "yopmail.com", "guerrillamail.com", "guerrillamail.net", "sharklasers.com",
            "10minutemail.com", "10minutemail.net", "tempmail.com", "temp-mail.org", "temp-mail.io",
            "throwawaymail.com", "trashmail.com", "getnada.com", "dispostable.com", "maildrop.cc",
            "fakeinbox.com", "mintemail.com", "mohmal.com", "emailondeck.com", "tempinbox.com",
            "spamgourmet.com", "mailnesia.com", "mytemp.email", "tempail.com", "burnermail.io"
        };

        /// <summary>Mensaje de error, o null si el correo se puede usar.</summary>
        public static string? Validar(string correo)
        {
            if (!MailAddress.TryCreate(correo, out var direccion) || direccion.Address != correo)
                return "El correo no tiene un formato válido.";

            var dominio = direccion.Host;
            var punto = dominio.LastIndexOf('.');
            if (punto <= 0 || dominio.Length - punto - 1 < 2)
                return "El dominio del correo no es válido (por ejemplo: nombre@gmail.com).";

            if (DominiosDesechables.Contains(dominio))
                return "No se permiten correos temporales o desechables. Usa tu correo personal o de trabajo.";

            return null;
        }
    }

    /// <summary>
    /// Verificación del correo con un código de 6 dígitos (el usuario demuestra que el correo es suyo).
    /// - El código se envía al registrarse y cuando se pide de nuevo; vence a los 15 minutos.
    /// - En la base solo se guarda un resumen HMAC-SHA256 del código, nunca el código.
    /// - Máximo 5 intentos por código; después hay que pedir uno nuevo.
    /// - Entre un envío y otro deben pasar al menos 60 segundos.
    /// - Las respuestas de "reenviar" no revelan si el correo está registrado.
    /// </summary>
    public class VerificacionCorreoService
    {
        public const int MinutosVigencia = 15;
        public const int IntentosMaximos = 5;
        public const int SegundosEntreEnvios = 60;

        public const string MensajeCodigoInvalido = "El código no es correcto o ya venció. Revisa el correo o pide uno nuevo.";

        private readonly CivixDbContext _context;
        private readonly IEnviadorCorreo _enviadorCorreo;
        private readonly AuthService _authService;
        private readonly IHostEnvironment _entorno;
        private readonly ILogger<VerificacionCorreoService> _logger;
        private readonly byte[] _clave;

        public VerificacionCorreoService(
            CivixDbContext context,
            IEnviadorCorreo enviadorCorreo,
            AuthService authService,
            JwtOptions jwt,
            IHostEnvironment entorno,
            ILogger<VerificacionCorreoService> logger)
        {
            _context = context;
            _enviadorCorreo = enviadorCorreo;
            _authService = authService;
            _entorno = entorno;
            _logger = logger;

            // Clave propia para los códigos, derivada de Jwt:Key.
            _clave = SHA256.HashData(Encoding.UTF8.GetBytes("civix-verificacion-correo:" + jwt.Key));
        }

        /// <summary>
        /// Genera un código nuevo para el usuario (si su correo no está verificado) y lo envía.
        /// No hace nada si se pidió otro hace menos de 60 segundos.
        /// </summary>
        public async Task EnviarCodigoAsync(string correo, CancellationToken cancelacion = default)
        {
            var normalizado = correo.Trim().ToLowerInvariant();
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Correo == normalizado && u.Activo && !u.CorreoVerificado, cancelacion);

            if (usuario is null)
                return;

            var ahora = DateTime.Now;
            if (usuario.CodigoVerificacionExpira is DateTime expira &&
                expira.AddMinutes(-MinutosVigencia).AddSeconds(SegundosEntreEnvios) > ahora)
            {
                _logger.LogInformation("Código de verificación pedido de nuevo antes de 60 segundos: se ignora.");
                return;
            }

            var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            usuario.CodigoVerificacionHash = Resumir(usuario.Id, codigo);
            usuario.CodigoVerificacionExpira = ahora.AddMinutes(MinutosVigencia);
            usuario.IntentosVerificacion = 0;
            await _context.SaveChangesAsync(cancelacion);

            try
            {
                var enviado = await _enviadorCorreo.EnviarAsync(
                    usuario.Correo, $"{codigo} es tu código de verificación de CIVIX",
                    ConstruirCorreo(usuario.Nombre, codigo), cancelacion);

                if (!enviado)
                {
                    if (_entorno.IsDevelopment())
                    {
                        // Sin SMTP configurado: en desarrollo el código se muestra en la consola para probar el flujo.
                        _logger.LogWarning("[CIVIX] SMTP no configurado. Código de verificación para {Correo}: {Codigo}",
                            usuario.Correo, codigo);
                    }
                    else
                    {
                        _logger.LogError("No hay servidor SMTP configurado: no se pudo enviar el código de verificación.");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el código de verificación a {Correo}.", usuario.Correo);
            }
        }

        /// <summary>
        /// Comprueba el código. Si es correcto, marca el correo como verificado y devuelve la sesión
        /// (el usuario entra sin volver a escribir la contraseña).
        /// </summary>
        public async Task<ResultadoOperacion<AuthResponseDto>> VerificarAsync(
            string correo, string codigo, CancellationToken cancelacion = default)
        {
            var normalizado = correo.Trim().ToLowerInvariant();
            var usuario = await _context.Usuarios
                .Include(u => u.UsuariosRoles)
                    .ThenInclude(ur => ur.Rol)
                .FirstOrDefaultAsync(u => u.Correo == normalizado && u.Activo, cancelacion);

            if (usuario is null || usuario.CorreoVerificado || usuario.CodigoVerificacionHash is null)
            {
                return usuario?.CorreoVerificado == true
                    ? ResultadoOperacion<AuthResponseDto>.Conflicto("Este correo ya está verificado. Inicia sesión.")
                    : ResultadoOperacion<AuthResponseDto>.Invalido(MensajeCodigoInvalido);
            }

            if (usuario.CodigoVerificacionExpira is null || usuario.CodigoVerificacionExpira < DateTime.Now)
                return ResultadoOperacion<AuthResponseDto>.Invalido("El código venció. Pide uno nuevo.");

            if (usuario.IntentosVerificacion >= IntentosMaximos)
                return ResultadoOperacion<AuthResponseDto>.Invalido(
                    "Superaste el número de intentos con este código. Pide uno nuevo.");

            var esperado = Convert.FromBase64String(usuario.CodigoVerificacionHash);
            var recibido = Convert.FromBase64String(Resumir(usuario.Id, (codigo ?? string.Empty).Trim()));

            if (!CryptographicOperations.FixedTimeEquals(esperado, recibido))
            {
                usuario.IntentosVerificacion++;
                await _context.SaveChangesAsync(cancelacion);

                var restantes = IntentosMaximos - usuario.IntentosVerificacion;
                return ResultadoOperacion<AuthResponseDto>.Invalido(restantes > 0
                    ? $"El código no es correcto. Te quedan {restantes} intento(s)."
                    : "El código no es correcto. Pide uno nuevo.");
            }

            usuario.CorreoVerificado = true;
            usuario.CodigoVerificacionHash = null;
            usuario.CodigoVerificacionExpira = null;
            usuario.IntentosVerificacion = 0;
            await _context.SaveChangesAsync(cancelacion);

            return ResultadoOperacion<AuthResponseDto>.Ok(_authService.GenerarRespuesta(usuario));
        }

        private string Resumir(int usuarioId, string codigo)
        {
            var datos = Encoding.UTF8.GetBytes($"{usuarioId}:{codigo}");
            return Convert.ToBase64String(HMACSHA256.HashData(_clave, datos));
        }

        private static string ConstruirCorreo(string nombre, string codigo)
        {
            var nombreSeguro = WebUtility.HtmlEncode(nombre);
            return $"""
                <div style="font-family:Arial,Helvetica,sans-serif;color:#24333b;max-width:520px">
                  <h2 style="color:#102a35;margin-bottom:4px">Verifica tu correo</h2>
                  <p>Hola, {nombreSeguro}:</p>
                  <p>Usa este código para activar tu cuenta de CIVIX:</p>
                  <p style="font-size:32px;font-weight:bold;letter-spacing:8px;color:#102a35;margin:16px 0">{codigo}</p>
                  <p>El código vence en {MinutosVigencia} minutos. Si no creaste una cuenta en CIVIX, ignora este mensaje.</p>
                  <p style="color:#5f6d76;font-size:12px">CIVIX · Control de obra</p>
                </div>
                """;
        }
    }
}
