using civix_backend.Models;

namespace civix_backend.Services
{
    /// <summary>Porcentajes con los que se liquida una cotización.</summary>
    public record CondicionesCotizacion(
        string TipoContrato,
        decimal PorcentajeAdministracion,
        decimal PorcentajeImprevistos,
        decimal PorcentajeUtilidad,
        decimal PorcentajeIva,
        decimal PorcentajeRetencion,
        decimal BaseMinimaRetencion);

    /// <summary>Resultado de liquidar una cotización.</summary>
    public record LiquidacionCotizacion(
        decimal CostoDirecto,
        decimal ValorAdministracion,
        decimal ValorImprevistos,
        decimal ValorUtilidad,
        decimal SubtotalAntesIva,
        decimal BaseIva,
        decimal ValorIva,
        decimal Total,
        decimal ValorRetencion,
        decimal ValorNeto)
    {
        /// <summary>Presupuesto de costos de la obra: lo que se espera gastar (costo directo + A + I).</summary>
        public decimal PresupuestoCostos => CostoDirecto + ValorAdministracion + ValorImprevistos;
    }

    /// <summary>
    /// Liquidación de una cotización como se hace en la construcción en Colombia:
    ///
    ///   Costo directo (CD)          = suma de los ítems (cantidad × precio unitario)
    ///   Administración (A)          = CD × %A
    ///   Imprevistos (I)             = CD × %I
    ///   Utilidad (U)                = CD × %U
    ///   Subtotal antes de IVA       = CD + A + I + U
    ///   Base del IVA                = U, si es "Obra con AIU" (Decreto 1372 de 1992, art. 3)
    ///                               = subtotal antes de IVA, si es "Suministro o servicio"
    ///   IVA                         = base × %IVA
    ///   Total                       = subtotal antes de IVA + IVA
    ///   Retención en la fuente      = subtotal antes de IVA × %retención, si supera la base mínima
    ///                                 (la practica el cliente al pagar; es informativa)
    ///   Valor neto a recibir        = total − retención
    ///
    /// Cada valor se redondea a 2 decimales para que la suma coincida con lo que se muestra.
    /// </summary>
    public static class CalculadoraCotizacion
    {
        public static LiquidacionCotizacion Calcular(
            IEnumerable<(decimal Cantidad, decimal PrecioUnitario)> items, CondicionesCotizacion condiciones)
        {
            var costoDirecto = items.Sum(i => Redondear(i.Cantidad * i.PrecioUnitario));

            var administracion = Porcentaje(costoDirecto, condiciones.PorcentajeAdministracion);
            var imprevistos = Porcentaje(costoDirecto, condiciones.PorcentajeImprevistos);
            var utilidad = Porcentaje(costoDirecto, condiciones.PorcentajeUtilidad);
            var subtotal = costoDirecto + administracion + imprevistos + utilidad;

            var baseIva = condiciones.TipoContrato == TiposContrato.ObraConAiu ? utilidad : subtotal;
            var iva = Porcentaje(baseIva, condiciones.PorcentajeIva);
            var total = subtotal + iva;

            var retencion = condiciones.PorcentajeRetencion > 0 && subtotal >= condiciones.BaseMinimaRetencion
                ? Porcentaje(subtotal, condiciones.PorcentajeRetencion)
                : 0m;

            return new LiquidacionCotizacion(
                costoDirecto, administracion, imprevistos, utilidad, subtotal,
                baseIva, iva, total, retencion, total - retencion);
        }

        private static decimal Porcentaje(decimal valor, decimal porcentaje) => Redondear(valor * porcentaje / 100m);

        private static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
    }
}
