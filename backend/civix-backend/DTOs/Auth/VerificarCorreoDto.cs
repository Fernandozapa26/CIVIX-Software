using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.Auth
{
    /// <summary>Cuerpo de POST /api/auth/verificar-correo.</summary>
    public class VerificarCorreoDto
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [StringLength(255)]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe el código que te enviamos.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "El código tiene 6 dígitos.")]
        public string Codigo { get; set; } = string.Empty;
    }
}
