using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.Cotizaciones
{
    /// <summary>GET y PUT /api/parametros-tributarios.</summary>
    public class ParametrosTributariosDto
    {
        [Range(0, 30, ErrorMessage = "El IVA debe estar entre 0 % y 30 %.")]
        public decimal PorcentajeIva { get; set; }

        [Range(0, 20, ErrorMessage = "La retención debe estar entre 0 % y 20 %.")]
        public decimal PorcentajeRetencionConstruccion { get; set; }

        [Range(1, 10_000_000, ErrorMessage = "Escribe el valor de la UVT del año.")]
        public decimal ValorUvt { get; set; }

        [Range(0, 10_000, ErrorMessage = "La base mínima de retención no es válida.")]
        public decimal BaseMinimaRetencionUvt { get; set; }

        [Range(0, 50, ErrorMessage = "La administración debe estar entre 0 % y 50 %.")]
        public decimal AdministracionPorDefecto { get; set; }

        [Range(0, 50, ErrorMessage = "Los imprevistos deben estar entre 0 % y 50 %.")]
        public decimal ImprevistosPorDefecto { get; set; }

        [Range(0, 50, ErrorMessage = "La utilidad debe estar entre 0 % y 50 %.")]
        public decimal UtilidadPorDefecto { get; set; }

        [Range(1, 365, ErrorMessage = "La validez debe estar entre 1 y 365 días.")]
        public int ValidezDiasPorDefecto { get; set; }

        /// <summary>Solo lectura: base mínima de retención en pesos (UVT × base en UVT).</summary>
        public decimal BaseMinimaRetencionPesos { get; set; }

        public DateTime? FechaActualizacion { get; set; }
        public string? ActualizadoPor { get; set; }
    }
}
