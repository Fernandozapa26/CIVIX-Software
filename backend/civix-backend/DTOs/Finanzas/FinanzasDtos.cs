using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.Finanzas
{
    /// <summary>Cuerpo de POST y PUT /api/obras/{obraId}/gastos.</summary>
    public class GuardarGastoDto
    {
        [Required(ErrorMessage = "Selecciona la categoría del gasto.")]
        public string Categoria { get; set; } = string.Empty;

        [Required(ErrorMessage = "Describe el gasto.")]
        [StringLength(250, ErrorMessage = "El concepto admite máximo 250 caracteres.")]
        public string Concepto { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe el nombre del proveedor o contratista.")]
        [StringLength(150, ErrorMessage = "El proveedor admite máximo 150 caracteres.")]
        public string ProveedorNombre { get; set; } = string.Empty;

        /// <summary>NIT ("900123456-8") o cédula del proveedor. Opcional.</summary>
        [StringLength(25)]
        public string? ProveedorDocumento { get; set; }

        /// <summary>
        /// Número de la factura, cuenta de cobro o recibo del proveedor. Obligatorio salvo cuando
        /// <see cref="SoporteInterno"/> es verdadero: entonces CIVIX genera el número y este se ignora.
        /// </summary>
        [StringLength(50, ErrorMessage = "El número del soporte admite máximo 50 caracteres.")]
        public string NumeroSoporte { get; set; } = string.Empty;

        /// <summary>
        /// El proveedor no entregó factura: CIVIX genera un documento soporte consecutivo (DS-AAAA-NNNN).
        /// Solo se tiene en cuenta al registrar el gasto; después no se puede cambiar.
        /// </summary>
        public bool SoporteInterno { get; set; }

        [Required(ErrorMessage = "Indica la fecha del gasto.")]
        public DateTime? FechaGasto { get; set; }

        [Range(0.01, 999999999999, ErrorMessage = "El valor antes de IVA debe ser mayor que cero.")]
        public decimal ValorBase { get; set; }

        [Range(0, 999999999999, ErrorMessage = "El IVA no puede ser negativo.")]
        public decimal ValorIva { get; set; }

        [StringLength(500, ErrorMessage = "La observación admite máximo 500 caracteres.")]
        public string? Observacion { get; set; }
    }

    /// <summary>Cuerpo de POST y PUT /api/obras/{obraId}/pagos.</summary>
    public class GuardarPagoDto
    {
        [Required(ErrorMessage = "Selecciona el tipo de pago.")]
        public string Tipo { get; set; } = string.Empty;

        [Range(0.01, 999999999999, ErrorMessage = "El valor del pago debe ser mayor que cero.")]
        public decimal Valor { get; set; }

        [Required(ErrorMessage = "Indica la fecha del pago.")]
        public DateTime? FechaPago { get; set; }

        [Required(ErrorMessage = "Selecciona el medio de pago.")]
        public string MedioPago { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "La referencia admite máximo 100 caracteres.")]
        public string? Referencia { get; set; }

        [StringLength(500, ErrorMessage = "La observación admite máximo 500 caracteres.")]
        public string? Observacion { get; set; }
    }

    public class GastoObraDto
    {
        public int Id { get; set; }
        public int ObraId { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Concepto { get; set; } = string.Empty;
        public string ProveedorNombre { get; set; } = string.Empty;
        public string? ProveedorDocumento { get; set; }
        public string NumeroSoporte { get; set; } = string.Empty;
        /// <summary>Verdadero si <see cref="NumeroSoporte"/> es un documento soporte generado por CIVIX.</summary>
        public bool SoporteInterno { get; set; }
        public DateTime FechaGasto { get; set; }
        public decimal ValorBase { get; set; }
        public decimal ValorIva { get; set; }
        public decimal ValorTotal { get; set; }
        public string? Observacion { get; set; }
        public bool TieneArchivoSoporte { get; set; }
        public DateTime FechaRegistro { get; set; }
        public int RegistradoPorUsuarioId { get; set; }
        public string RegistradoPor { get; set; } = string.Empty;

        /// <summary>Solo al registrar o editar: aviso si con este gasto la obra supera su presupuesto.</summary>
        public string? AdvertenciaPresupuesto { get; set; }
    }

    public class PagoObraDto
    {
        public int Id { get; set; }
        public int ObraId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public DateTime FechaPago { get; set; }
        public string MedioPago { get; set; } = string.Empty;
        public string? Referencia { get; set; }
        public string? Observacion { get; set; }
        public DateTime FechaRegistro { get; set; }
        public int RegistradoPorUsuarioId { get; set; }
        public string RegistradoPor { get; set; } = string.Empty;
    }

    public class TotalCategoriaDto
    {
        public string Categoria { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public decimal Porcentaje { get; set; }
    }

    /// <summary>
    /// Control financiero completo de una obra (GET /api/obras/{obraId}/finanzas).
    /// - Presupuesto: lo que la obra puede gastar (al aprobar la cotización: costo directo + administración + imprevistos).
    /// - Valor del contrato: lo que el cliente debe pagar (total de la cotización aprobada, con IVA).
    /// - Ejecutado: materiales (cantidad × precio) + gastos (valor total de cada soporte).
    /// </summary>
    public class ResumenFinanzasObraDto
    {
        public int ObraId { get; set; }
        public string ObraNombre { get; set; } = string.Empty;
        public string ObraEstado { get; set; } = string.Empty;
        public string? CotizacionNumero { get; set; }

        public decimal Presupuesto { get; set; }
        public decimal ValorContrato { get; set; }

        public decimal EjecutadoMateriales { get; set; }
        public decimal EjecutadoGastos { get; set; }
        public decimal TotalEjecutado { get; set; }
        public decimal Saldo { get; set; }
        public decimal PorcentajeEjecutado { get; set; }

        /// <summary>IVA pagado a proveedores en los gastos con factura (informativo).</summary>
        public decimal IvaPagado { get; set; }

        /// <summary>Avance físico de la obra (%), según los avances registrados.</summary>
        public int AvanceFisico { get; set; }

        /// <summary>Puntos que el gasto va por delante (+) o por detrás (−) del avance físico.</summary>
        public decimal Desviacion { get; set; }

        /// <summary>"Sin presupuesto", "Dentro del presupuesto", "En riesgo" o "Sobrecosto".</summary>
        public string Semaforo { get; set; } = string.Empty;

        public string MensajeSemaforo { get; set; } = string.Empty;

        public decimal TotalCobrado { get; set; }
        public decimal PorCobrar { get; set; }
        public decimal PorcentajeCobrado { get; set; }

        /// <summary>Cobrado − ejecutado: caja de la obra hoy (negativo = la empresa está financiando la obra).</summary>
        public decimal FlujoCaja { get; set; }

        public List<TotalCategoriaDto> PorCategoria { get; set; } = new();
        public int MaterialesSinPrecio { get; set; }
    }

    /// <summary>Respuesta de GET /api/obras/{obraId}/finanzas: resumen, gastos y pagos.</summary>
    public class FinanzasObraDto
    {
        public ResumenFinanzasObraDto Resumen { get; set; } = new();
        public List<GastoObraDto> Gastos { get; set; } = new();
        public List<PagoObraDto> Pagos { get; set; } = new();
    }
}
