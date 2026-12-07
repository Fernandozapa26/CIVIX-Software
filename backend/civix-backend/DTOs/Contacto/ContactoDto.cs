using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.Contacto
{
    /// <summary>
    /// Datos que envía el formulario público de contacto de la landing.
    /// El servidor arma el correo y lo entrega al SMTP configurado.
    /// </summary>
    public class ContactoDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [StringLength(255, ErrorMessage = "El correo admite máximo 255 caracteres.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El mensaje es obligatorio.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "El mensaje debe tener entre 10 y 2000 caracteres.")]
        public string Mensaje { get; set; } = string.Empty;
    }
}
