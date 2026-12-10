# ADR-0005 — Control financiero completo y liquidación tributaria

- **Estado:** Aceptado
- **Reemplaza en parte:** ADR-0004 (que dejaba fuera la mano de obra, los equipos y la facturación)

## Contexto

En la revisión del proyecto se señaló que CIVIX solo controlaba el costo de los materiales y que las
cotizaciones no tenían IVA. En la construcción en Colombia:

- Una obra gasta en materiales, mano de obra, equipos, transporte y subcontratos, y cada gasto debe tener soporte
  (factura, cuenta de cobro o recibo).
- Las cotizaciones se liquidan con **AIU** (Administración, Imprevistos y Utilidad) sobre el costo directo.
- En los contratos de construcción de inmuebles el IVA se liquida sobre la **utilidad** (art. 3 del Decreto 1372 de
  1992, compilado en el art. 1.3.1.7.9 del Decreto 1625 de 2016); en suministros y servicios, sobre todo el valor.
- El cliente practica retención en la fuente al pagar; las tarifas y la UVT cambian por ley o decreto.

## Decisión

1. **Gastos de obra** (`dbo.GastosObra`): categorías Mano de obra, Equipos, Transporte, Subcontratos y Otros; proveedor
   con NIT o cédula (el NIT se valida con el dígito de verificación de la DIAN); número de soporte obligatorio; valor
   antes de IVA, IVA y total; archivo de la factura privado. No se puede repetir el mismo soporte del mismo proveedor
   en la obra. Los materiales siguen en su módulo y se suman en el resumen.
2. **Pagos del cliente** (`dbo.PagosObra`): anticipo, abonos y pago final; no pueden superar el valor del contrato.
3. **Resumen financiero** calculado al consultar (nada se acumula en columnas): presupuesto, ejecutado
   (materiales + gastos), saldo, valor del contrato, cobrado, cartera, flujo de caja y ejecutado por categoría.
4. **Semáforo**: compara el % del presupuesto ejecutado con el avance físico. Sobrecosto si el saldo es negativo;
   En riesgo si el gasto va más de 10 puntos por delante del avance; Dentro del presupuesto en otro caso.
5. **Parámetros tributarios** (`dbo.ParametrosTributarios`, una fila) editables por el Administrador: IVA, retención en
   contratos de construcción, UVT, base mínima de retención y AIU sugerido. No se escriben en el código.
6. **Liquidación de la cotización** (`CalculadoraCotizacion`, igual en backend y frontend):
   CD + A + I + U; IVA sobre U ("Obra con AIU") o sobre el subtotal ("Suministro o servicio"); retención estimada
   sobre el subtotal si supera la base mínima. Cada cotización guarda sus porcentajes.
7. **Presupuesto de la obra al aprobar** = costo directo + administración + imprevistos (lo que se puede gastar). El
   total con IVA es el valor del contrato (lo que paga el cliente). La utilidad no es un costo.

## Consecuencias

- El saldo de Materiales y el de Finanzas coinciden porque ambos descuentan todos los costos.
- Las cotizaciones anteriores quedan como "Obra con AIU" al 0 %: no cambia ningún valor.
- CIVIX no reemplaza la contabilidad ni emite factura electrónica: las tarifas deben validarlas un contador, y la
  facturación electrónica ante la DIAN queda como trabajo futuro.

## Trazabilidad

`database/scripts/010_gastos_pagos_obra.sql` · `database/scripts/011_parametros_tributarios_aiu.sql` ·
`FinanzasServiceTests` · `CalculadoraCotizacionTests` · `liquidacion.spec.ts`
