using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.Cotizaciones
{
    /// <summary>Ítem o concepto de la cotización (RF-008).</summary>
    public class ItemCotizacionDto
    {
        [Required(ErrorMessage = "Cada ítem necesita un concepto.")]
        [StringLength(250, ErrorMessage = "El concepto admite máximo 250 caracteres.")]
        public string Concepto { get; set; } = string.Empty;

        [Range(0.001, 999999999, ErrorMessage = "La cantidad de cada ítem debe ser mayor que cero.")]
        public decimal Cantidad { get; set; }

        [Range(0, 999999999999, ErrorMessage = "El precio unitario no puede ser negativo.")]
        public decimal PrecioUnitario { get; set; }
    }

    /// <summary>Cuerpo de POST y PUT /api/cotizaciones.</summary>
    public class GuardarCotizacionDto
    {
        [Required(ErrorMessage = "El nombre del proyecto es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre del proyecto admite máximo 150 caracteres.")]
        public string NombreProyecto { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona el cliente.")]
        public int ClienteId { get; set; }

        public DateTime? Fecha { get; set; }

        [StringLength(250, ErrorMessage = "La ubicación admite máximo 250 caracteres.")]
        public string? Ubicacion { get; set; }

        [StringLength(1000, ErrorMessage = "La descripción admite máximo 1000 caracteres.")]
        public string? Descripcion { get; set; }

        [MinLength(1, ErrorMessage = "Agrega al menos un ítem.")]
        public List<ItemCotizacionDto> Items { get; set; } = new();

        // ---------- Condiciones económicas (si no se envían: Obra con AIU y 0 %) ----------

        /// <summary>"Obra con AIU" o "Suministro o servicio".</summary>
        public string? TipoContrato { get; set; }

        [Range(0, 50, ErrorMessage = "La administración debe estar entre 0 % y 50 %.")]
        public decimal? PorcentajeAdministracion { get; set; }

        [Range(0, 50, ErrorMessage = "Los imprevistos deben estar entre 0 % y 50 %.")]
        public decimal? PorcentajeImprevistos { get; set; }

        [Range(0, 50, ErrorMessage = "La utilidad debe estar entre 0 % y 50 %.")]
        public decimal? PorcentajeUtilidad { get; set; }

        [Range(0, 30, ErrorMessage = "El IVA debe estar entre 0 % y 30 %.")]
        public decimal? PorcentajeIva { get; set; }

        /// <summary>Si es true, se estima la retención en la fuente con los parámetros vigentes.</summary>
        public bool AplicaRetencion { get; set; }

        [Range(1, 365, ErrorMessage = "La validez debe estar entre 1 y 365 días.")]
        public int? ValidezDias { get; set; }

        [StringLength(250, ErrorMessage = "La forma de pago admite máximo 250 caracteres.")]
        public string? FormaPago { get; set; }
    }

    /// <summary>Cuerpo de POST /api/cotizaciones/{id}/aprobar.</summary>
    public class AprobarCotizacionDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona el ingeniero responsable de la obra.")]
        public int ResponsableId { get; set; }

        /// <summary>Si viene vacío se usa el nombre del proyecto de la cotización.</summary>
        [StringLength(150)]
        public string? NombreObra { get; set; }

        public DateTime? FechaInicio { get; set; }

        public DateTime? FechaFinEstimada { get; set; }
    }

    /// <summary>Fila del listado de cotizaciones.</summary>
    public class CotizacionResumenDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string NombreProyecto { get; set; } = string.Empty;
        public int? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public int CreadoPorUsuarioId { get; set; }
        public string CreadoPor { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public decimal Total { get; set; }
        public int CantidadItems { get; set; }
        public int? ObraId { get; set; }
        public string? ObraNombre { get; set; }
    }

    public class ItemCotizacionDetalleDto
    {
        public int Id { get; set; }
        public string Concepto { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }

    /// <summary>Cotización completa con sus ítems (para editar, ver y generar el PDF).</summary>
    public class CotizacionDetalleDto : CotizacionResumenDto
    {
        public string? ClienteCorreo { get; set; }
        public string? Ubicacion { get; set; }
        public string? Descripcion { get; set; }
        public DateTime? FechaDecision { get; set; }
        public string? DecididaPor { get; set; }
        public List<ItemCotizacionDetalleDto> Items { get; set; } = new();

        // ---------- Liquidación ----------
        public string TipoContrato { get; set; } = string.Empty;
        public decimal PorcentajeAdministracion { get; set; }
        public decimal PorcentajeImprevistos { get; set; }
        public decimal PorcentajeUtilidad { get; set; }
        public decimal PorcentajeIva { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal CostoDirecto { get; set; }
        public decimal ValorAdministracion { get; set; }
        public decimal ValorImprevistos { get; set; }
        public decimal ValorUtilidad { get; set; }
        public decimal SubtotalAntesIva => CostoDirecto + ValorAdministracion + ValorImprevistos + ValorUtilidad;
        public decimal BaseIva { get; set; }
        public decimal ValorIva { get; set; }
        public decimal ValorRetencion { get; set; }
        public decimal ValorNeto => Total - ValorRetencion;
        public int ValidezDias { get; set; }
        public DateTime ValidaHasta => Fecha.AddDays(ValidezDias);
        public string? FormaPago { get; set; }

        // ---------- Datos tributarios del cliente ----------
        public string? ClienteTipoDocumento { get; set; }
        public string? ClienteNumeroDocumento { get; set; }
        public string? ClienteTelefono { get; set; }
    }
}
