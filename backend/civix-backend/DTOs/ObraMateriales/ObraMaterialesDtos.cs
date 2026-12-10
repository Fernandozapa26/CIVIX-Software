using System.ComponentModel.DataAnnotations;

namespace civix_backend.DTOs.ObraMateriales
{
    /// <summary>Cuerpo de POST /api/obras/{obraId}/materiales (RF-006).</summary>
    public class RegistrarObraMaterialDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un material.")]
        public int MaterialId { get; set; }

        [Range(0.001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public decimal Cantidad { get; set; }

        /// <summary>"Pedido" o "En bodega".</summary>
        [Required(ErrorMessage = "Selecciona el estado.")]
        public string Estado { get; set; } = string.Empty;

        public int? CotizacionId { get; set; }

        /// <summary>Precio de esta compra. Si no se envía, se usa el precio del catálogo.</summary>
        [Range(0, 999999999999, ErrorMessage = "El precio unitario no puede ser negativo.")]
        public decimal? PrecioUnitario { get; set; }
    }

    /// <summary>Cuerpo de PUT /api/obras/{obraId}/materiales/{id}.</summary>
    public class ActualizarObraMaterialDto
    {
        [Range(0.001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public decimal Cantidad { get; set; }

        [Required(ErrorMessage = "Selecciona el estado.")]
        public string Estado { get; set; } = string.Empty;

        public int? CotizacionId { get; set; }

        /// <summary>Precio de esta compra. Si no se envía, se conserva el que tenía.</summary>
        [Range(0, 999999999999, ErrorMessage = "El precio unitario no puede ser negativo.")]
        public decimal? PrecioUnitario { get; set; }
    }

    /// <summary>Material de una obra con sus cantidades calculadas (RF-007).</summary>
    public class ObraMaterialDto
    {
        public int Id { get; set; }
        public int ObraId { get; set; }
        public string ObraNombre { get; set; } = string.Empty;
        public int MaterialId { get; set; }
        public string MaterialNombre { get; set; } = string.Empty;
        public string UnidadMedida { get; set; } = string.Empty;
        public int? CotizacionId { get; set; }
        public string? CotizacionNumero { get; set; }
        public decimal Cantidad { get; set; }
        public decimal CantidadRetirada { get; set; }
        public decimal CantidadDisponible { get; set; }

        /// <summary>Precio unitario de esta compra.</summary>
        public decimal PrecioUnitario { get; set; }

        /// <summary>Costo del registro: Cantidad x PrecioUnitario, redondeado a pesos con dos decimales.</summary>
        public decimal CostoTotal => Math.Round(Cantidad * PrecioUnitario, 2);

        /// <summary>
        /// Solo en la respuesta de registrar o editar: aviso cuando, con este registro,
        /// los materiales superan el presupuesto de la obra. El registro sí se guarda.
        /// </summary>
        public string? AdvertenciaPresupuesto { get; set; }

        public string Estado { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }
        public string RegistradoPor { get; set; } = string.Empty;
        public int TotalRetiros { get; set; }
    }

    /// <summary>Cuerpo de POST /api/retiros-material.</summary>
    public class RegistrarRetiroDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona el material a retirar.")]
        public int ObraMaterialId { get; set; }

        [Range(0.001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public decimal Cantidad { get; set; }

        [Required(ErrorMessage = "Indica quién retira el material.")]
        [StringLength(150, ErrorMessage = "El nombre admite máximo 150 caracteres.")]
        public string RetiradoPor { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona la obra de destino.")]
        public int ObraDestinoId { get; set; }

        [StringLength(500, ErrorMessage = "La observación admite máximo 500 caracteres.")]
        public string? Observacion { get; set; }
    }

    public class RetiroMaterialDto
    {
        public int Id { get; set; }
        public int ObraMaterialId { get; set; }
        public string MaterialNombre { get; set; } = string.Empty;
        public string UnidadMedida { get; set; } = string.Empty;
        public int ObraOrigenId { get; set; }
        public string ObraOrigenNombre { get; set; } = string.Empty;
        public int ObraDestinoId { get; set; }
        public string ObraDestinoNombre { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public string RetiradoPor { get; set; } = string.Empty;
        public string RegistradoPor { get; set; } = string.Empty;
        public DateTime FechaRetiro { get; set; }
        public string? Observacion { get; set; }
    }

    /// <summary>Opción para el selector de obras.</summary>
    public class ObraOpcionDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Ubicacion { get; set; }
    }

    /// <summary>Opción para el selector de cotizaciones.</summary>
    public class CotizacionOpcionDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    /// <summary>
    /// Control financiero de la obra (GET /api/obras/{obraId}/materiales/resumen-financiero).
    /// Presupuesto: el de la obra, que al aprobar la cotización toma su total.
    /// Ejecutado: suma del costo de todos los materiales registrados, desde que se piden.
    /// </summary>
    public class ResumenFinancieroObraDto
    {
        public int ObraId { get; set; }
        public decimal Presupuesto { get; set; }
        public int? CotizacionId { get; set; }
        public string? CotizacionNumero { get; set; }
        /// <summary>Costo de los materiales.</summary>
        public decimal Ejecutado { get; set; }

        /// <summary>Gastos de la obra distintos de los materiales (módulo de Finanzas).</summary>
        public decimal OtrosGastos { get; set; }

        /// <summary>Ejecutado + OtrosGastos.</summary>
        public decimal EjecutadoTotal { get; set; }

        /// <summary>Presupuesto − EjecutadoTotal.</summary>
        public decimal Saldo { get; set; }
        public decimal PorcentajeEjecutado { get; set; }
        public bool Excedido { get; set; }
        public int MaterialesSinPrecio { get; set; }
    }
}
