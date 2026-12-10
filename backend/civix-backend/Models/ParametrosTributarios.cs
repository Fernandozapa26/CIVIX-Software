namespace civix_backend.Models
{
    /// <summary>
    /// Tabla dbo.ParametrosTributarios (script 011): una sola fila (Id = 1) con las tarifas que usa
    /// CIVIX para cotizar. Las tarifas cambian por ley o decreto (por ejemplo, la UVT cada año o las
    /// tarifas de retención), por eso no están escritas en el código: el Administrador las actualiza.
    /// Cada cotización guarda una copia de los porcentajes con los que se calculó.
    /// </summary>
    public class ParametrosTributarios
    {
        public const int IdUnico = 1;

        public int Id { get; set; } = IdUnico;

        /// <summary>Tarifa general de IVA (%). En Colombia, 19 %.</summary>
        public decimal PorcentajeIva { get; set; } = 19m;

        /// <summary>Tarifa de retención en la fuente para contratos de construcción (%).</summary>
        public decimal PorcentajeRetencionConstruccion { get; set; } = 2m;

        /// <summary>Valor de la UVT del año en pesos.</summary>
        public decimal ValorUvt { get; set; } = 52_374m;

        /// <summary>Base mínima, en UVT, a partir de la cual se practica la retención.</summary>
        public decimal BaseMinimaRetencionUvt { get; set; } = 10m;

        /// <summary>Porcentajes de AIU que se sugieren al crear una cotización.</summary>
        public decimal AdministracionPorDefecto { get; set; } = 10m;
        public decimal ImprevistosPorDefecto { get; set; } = 5m;
        public decimal UtilidadPorDefecto { get; set; } = 5m;

        /// <summary>Días de validez sugeridos para una cotización.</summary>
        public int ValidezDiasPorDefecto { get; set; } = 30;

        public DateTime? FechaActualizacion { get; set; }

        public int? ActualizadoPorUsuarioId { get; set; }
    }

    /// <summary>Tipos de contrato de una cotización (CHECK de dbo.Cotizaciones.TipoContrato).</summary>
    public static class TiposContrato
    {
        /// <summary>
        /// Contrato de construcción de bien inmueble con AIU: el IVA se liquida sobre la utilidad
        /// (artículo 3 del Decreto 1372 de 1992, compilado en el artículo 1.3.1.7.9 del Decreto 1625 de 2016).
        /// </summary>
        public const string ObraConAiu = "Obra con AIU";

        /// <summary>Suministro, servicio o reparación: el IVA se liquida sobre el valor total antes de IVA.</summary>
        public const string SuministroOServicio = "Suministro o servicio";

        public static readonly string[] Todos = { ObraConAiu, SuministroOServicio };
    }
}
