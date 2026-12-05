# ADR-0002 — La aprobación de una cotización crea la obra

- **Estado:** Aceptado

## Contexto

La cotización es el inicio del trabajo con un cliente. Registrar la obra a mano después de aprobarla
duplicaba datos (cliente, responsable y valor) y podía generar diferencias entre ambos registros.

## Opciones consideradas

1. Cotización independiente de la obra.
2. Al aprobar la cotización, crear la obra automáticamente con sus datos.

## Decisión

Opción 2. Solo el Administrador aprueba o rechaza (`POST /api/cotizaciones/{id}/aprobar` y
`/rechazar`). Al aprobar se crea la obra con el cliente, el ingeniero responsable y un presupuesto igual
al total de la cotización. Las cotizaciones no se eliminan: se anulan con borrado lógico.

## Consecuencias

- Se reemplazó el módulo de Presupuestos por Cotizaciones generales (SOL-001).
- El total se recalcula en el servidor para evitar valores manipulados desde el navegador.

## Trazabilidad

RF-008, RF-009 y RF-010 · PR #7 · `database/scripts/006_cotizaciones.sql`
