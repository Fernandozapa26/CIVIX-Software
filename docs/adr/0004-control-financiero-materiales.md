# ADR-0004 — Control financiero de materiales

- **Estado:** Aceptado

## Contexto

La obra recibe como presupuesto el total de la cotización aprobada (ADR-0002), pero los materiales no tenían
precio y no había forma de saber cuánto del presupuesto se había gastado. El equipo necesita un control
financiero básico sin convertir CIVIX en un sistema contable.

## Opciones consideradas

1. Restar el costo de cada material directamente de la columna `Obras.Presupuesto`.
2. Guardar el precio en cada registro de material y calcular lo ejecutado y el saldo cuando se consultan.

## Decisión

Opción 2.

- El catálogo tiene un precio unitario de referencia (`Materiales.PrecioUnitario`).
- Cada material registrado en una obra guarda el precio de esa compra (`ObraMateriales.PrecioUnitario`):
  se sugiere el del catálogo y se puede cambiar. Un cambio posterior en el catálogo no altera lo ya registrado.
- Costo del registro = cantidad × precio unitario. Cuenta como ejecutado **desde que el material se pide**,
  porque ya es dinero comprometido.
- Saldo = presupuesto de la obra − suma de los costos. El presupuesto original no se modifica.
- Si un registro deja el saldo en negativo, **se guarda** y la API devuelve `advertenciaPresupuesto`;
  la pantalla muestra el sobrecosto en rojo.
- El resumen financiero (`GET /api/obras/{obraId}/materiales/resumen-financiero`) es solo para
  Administrador e Ingeniero; el cliente no lo ve.
- Los retiros hacia otra obra no trasladan el costo: queda en la obra donde se registró la compra.

## Consecuencias

- Borrar o editar un registro corrige el saldo automáticamente, porque se recalcula.
- Los materiales registrados antes del script 007 quedan con precio 0 y la pantalla los señala para editarlos.
- No se controlan otros gastos (mano de obra, equipos, facturación): siguen fuera del alcance.

## Trazabilidad

Módulo de Materiales · RF-006 y RF-007 · `database/scripts/007_precios_materiales.sql` ·
`ObraMaterialesServiceTests` (pruebas de precio, costo, saldo y advertencia)
