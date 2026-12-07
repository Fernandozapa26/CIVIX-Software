namespace civix_backend.Configuration
{
    /// <summary>
    /// Configuración del formulario público de contacto de la landing.
    /// El correo destino se puede cambiar sin recompilar (sección "Contacto").
    /// </summary>
    public class ContactoOptions
    {
        public const string Seccion = "Contacto";

        /// <summary>Bandeja que recibe los mensajes enviados desde la landing.</summary>
        public string CorreoDestino { get; set; } = "civixproyecto@gmail.com";
    }
}
