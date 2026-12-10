namespace civix_backend.Models
{
    /// <summary>
    /// Representa la tabla dbo.Usuarios. Guarda el hash de la contraseña,
    /// nunca la contraseña en texto plano.
    /// </summary>
    public class Usuario
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Correo { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;

        public DateTime FechaCreacion { get; set; }

        // ---------- Verificación del correo (script 012) ----------

        /// <summary>
        /// True cuando el usuario demostró que el correo es suyo con el código que se le envió.
        /// Las cuentas del registro público empiezan sin verificar y no pueden iniciar sesión hasta
        /// verificarlo; las que crea un Administrador y las anteriores al script 012 quedan verificadas.
        /// </summary>
        public bool CorreoVerificado { get; set; } = true;

        /// <summary>Resumen HMAC del código de 6 dígitos vigente (nunca se guarda el código).</summary>
        public string? CodigoVerificacionHash { get; set; }

        public DateTime? CodigoVerificacionExpira { get; set; }

        public int IntentosVerificacion { get; set; }

        // ---------- Datos para cotizar y facturar (script 012) ----------

        /// <summary>CC, NIT, CE o PAS (ver DocumentoIdentidad).</summary>
        public string? TipoDocumento { get; set; }

        /// <summary>Número normalizado; el NIT incluye el dígito de verificación ("900123456-8").</summary>
        public string? NumeroDocumento { get; set; }

        public string? Telefono { get; set; }

        public ICollection<UsuarioRol> UsuariosRoles { get; set; } = new List<UsuarioRol>();

        public ICollection<ObraUsuario> ObrasAsignadas { get; set; } = new List<ObraUsuario>();
    }
}
