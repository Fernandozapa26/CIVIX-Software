using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.Auth
{
    /// <summary>
    /// Datos para registrar un usuario.
    /// RolId solo se respeta cuando quien registra es un Administrador autenticado;
    /// en el registro público el usuario siempre queda como Cliente.
    /// </summary>
    public class RegisterDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [StringLength(255)]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "La contraseña debe incluir letras y números.")]
        public string Password { get; set; } = string.Empty;

        [Range(1, 3, ErrorMessage = "El rol indicado no existe.")]
        public int? RolId { get; set; }

        /// <summary>
        /// CC, NIT, CE o PAS. Obligatorio en el registro público (se usa en las cotizaciones del cliente);
        /// opcional cuando la cuenta la crea un Administrador.
        /// </summary>
        public string? TipoDocumento { get; set; }

        [StringLength(25, ErrorMessage = "El número de documento admite máximo 25 caracteres.")]
        public string? NumeroDocumento { get; set; }

        [StringLength(20, ErrorMessage = "El teléfono admite máximo 20 caracteres.")]
        [RegularExpression(@"^[0-9+()\-\s]*$", ErrorMessage = "El teléfono solo puede tener números, espacios, +, ( ) y -.")]
        public string? Telefono { get; set; }
    }
}
