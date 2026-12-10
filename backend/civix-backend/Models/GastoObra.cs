namespace civix_backend.Models
{
    /// <summary>
    /// Tabla dbo.GastosObra (script 010): gasto de una obra distinto de los materiales
    /// (mano de obra, equipos, transporte, subcontratos u otros), con su soporte contable.
    /// Los materiales siguen en dbo.ObraMateriales; el control financiero suma ambos.
    /// </summary>
    public class GastoObra
    {
        public int Id { get; set; }

        public int ObraId { get; set; }

        /// <summary>Una de <see cref="CategoriasGasto.Todas"/>.</summary>
        public string Categoria { get; set; } = string.Empty;

        public string Concepto { get; set; } = string.Empty;

        /// <summary>Proveedor, contratista o trabajador al que se le pagó.</summary>
        public string ProveedorNombre { get; set; } = string.Empty;

        /// <summary>NIT o cédula del proveedor, normalizado (solo dígitos y, si aplica, "-DV").</summary>
        public string? ProveedorDocumento { get; set; }

        /// <summary>Número de la factura, cuenta de cobro o recibo que soporta el gasto.</summary>
        public string NumeroSoporte { get; set; } = string.Empty;

        public DateTime FechaGasto { get; set; }

        /// <summary>Valor antes de IVA (base).</summary>
        public decimal ValorBase { get; set; }

        /// <summary>IVA facturado por el proveedor (0 si no aplica).</summary>
        public decimal ValorIva { get; set; }

        /// <summary>ValorBase + ValorIva. Lo calcula el servicio al guardar.</summary>
        public decimal ValorTotal { get; set; }

        public string? Observacion { get; set; }

        /// <summary>Nombre del archivo de soporte (PDF o imagen) guardado por el servidor, si se adjuntó.</summary>
        public string? ArchivoSoporte { get; set; }

        public DateTime FechaRegistro { get; set; }

        public int RegistradoPorUsuarioId { get; set; }

        public Obra Obra { get; set; } = null!;

        public Usuario RegistradoPor { get; set; } = null!;
    }

    /// <summary>
    /// Tabla dbo.PagosObra (script 010): dinero que el cliente pagó por la obra
    /// (anticipo, abonos y pago final). Con ellos se calcula la cartera pendiente.
    /// </summary>
    public class PagoObra
    {
        public int Id { get; set; }

        public int ObraId { get; set; }

        /// <summary>Uno de <see cref="TiposPago.Todos"/>.</summary>
        public string Tipo { get; set; } = string.Empty;

        public decimal Valor { get; set; }

        public DateTime FechaPago { get; set; }

        /// <summary>Uno de <see cref="MediosPago.Todos"/>.</summary>
        public string MedioPago { get; set; } = string.Empty;

        /// <summary>Número de transferencia, consignación o recibo de caja.</summary>
        public string? Referencia { get; set; }

        public string? Observacion { get; set; }

        public DateTime FechaRegistro { get; set; }

        public int RegistradoPorUsuarioId { get; set; }

        public Obra Obra { get; set; } = null!;

        public Usuario RegistradoPor { get; set; } = null!;
    }

    /// <summary>Categorías de los gastos de obra (CHECK de dbo.GastosObra).</summary>
    public static class CategoriasGasto
    {
        public const string ManoDeObra = "Mano de obra";
        public const string Equipos = "Equipos";
        public const string Transporte = "Transporte";
        public const string Subcontratos = "Subcontratos";
        public const string Otros = "Otros";

        public static readonly string[] Todas = { ManoDeObra, Equipos, Transporte, Subcontratos, Otros };
    }

    /// <summary>Tipos de pago del cliente (CHECK de dbo.PagosObra).</summary>
    public static class TiposPago
    {
        public const string Anticipo = "Anticipo";
        public const string Abono = "Abono";
        public const string PagoFinal = "Pago final";

        public static readonly string[] Todos = { Anticipo, Abono, PagoFinal };
    }

    /// <summary>Medios de pago (CHECK de dbo.PagosObra).</summary>
    public static class MediosPago
    {
        public const string Transferencia = "Transferencia";
        public const string Consignacion = "Consignación";
        public const string Efectivo = "Efectivo";
        public const string Cheque = "Cheque";

        public static readonly string[] Todos = { Transferencia, Consignacion, Efectivo, Cheque };
    }
}
