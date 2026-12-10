namespace civix_backend.Models
{
    /// <summary>
    /// Tabla dbo.Auditoria (script 013): quién creó, modificó o eliminó qué registro y cuándo.
    /// La escribe automáticamente AuditoriaInterceptor en cada guardado; nadie la edita.
    /// </summary>
    public class RegistroAuditoria
    {
        public long Id { get; set; }

        public DateTime Fecha { get; set; }

        /// <summary>Usuario autenticado que hizo el cambio (null si fue una acción pública, como el registro).</summary>
        public int? UsuarioId { get; set; }

        public string? UsuarioNombre { get; set; }

        /// <summary>"Crear", "Modificar" o "Eliminar".</summary>
        public string Accion { get; set; } = string.Empty;

        /// <summary>Tipo de registro, por ejemplo "Obra", "Cotizacion" o "GastoObra".</summary>
        public string Entidad { get; set; } = string.Empty;

        public string? EntidadId { get; set; }

        /// <summary>Campos y valores (al crear) o "campo: antes → después" (al modificar).</summary>
        public string? Detalle { get; set; }

        public string? DireccionIp { get; set; }
    }

    public static class AccionesAuditoria
    {
        public const string Crear = "Crear";
        public const string Modificar = "Modificar";
        public const string Eliminar = "Eliminar";
    }
}
