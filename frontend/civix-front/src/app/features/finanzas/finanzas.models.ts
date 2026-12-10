/** Categorías de los gastos de obra (dbo.GastosObra.Categoria). */
export const CATEGORIAS_GASTO = [
  'Mano de obra',
  'Equipos',
  'Transporte',
  'Subcontratos',
  'Otros',
] as const;
export type CategoriaGasto = (typeof CATEGORIAS_GASTO)[number];

export const TIPOS_PAGO = ['Anticipo', 'Abono', 'Pago final'] as const;
export type TipoPago = (typeof TIPOS_PAGO)[number];

export const MEDIOS_PAGO = ['Transferencia', 'Consignación', 'Efectivo', 'Cheque'] as const;
export type MedioPago = (typeof MEDIOS_PAGO)[number];

export type Semaforo = 'Sin presupuesto' | 'Dentro del presupuesto' | 'En riesgo' | 'Sobrecosto';

export interface GastoObra {
  id: number;
  obraId: number;
  categoria: CategoriaGasto;
  concepto: string;
  proveedorNombre: string;
  proveedorDocumento: string | null;
  numeroSoporte: string;
  /** El número lo generó CIVIX (documento soporte DS-AAAA-NNNN): no se puede editar. */
  soporteInterno: boolean;
  fechaGasto: string;
  valorBase: number;
  valorIva: number;
  valorTotal: number;
  observacion: string | null;
  tieneArchivoSoporte: boolean;
  fechaRegistro: string;
  registradoPorUsuarioId: number;
  registradoPor: string;
  advertenciaPresupuesto?: string | null;
}

export interface PagoObra {
  id: number;
  obraId: number;
  tipo: TipoPago;
  valor: number;
  fechaPago: string;
  medioPago: MedioPago;
  referencia: string | null;
  observacion: string | null;
  fechaRegistro: string;
  registradoPorUsuarioId: number;
  registradoPor: string;
}

export interface TotalCategoria {
  categoria: string;
  valor: number;
  porcentaje: number;
}

/** GET /api/obras/{obraId}/finanzas → resumen. */
export interface ResumenFinanzas {
  obraId: number;
  obraNombre: string;
  obraEstado: string;
  cotizacionNumero: string | null;
  presupuesto: number;
  valorContrato: number;
  ejecutadoMateriales: number;
  ejecutadoGastos: number;
  totalEjecutado: number;
  saldo: number;
  porcentajeEjecutado: number;
  ivaPagado: number;
  avanceFisico: number;
  desviacion: number;
  semaforo: Semaforo;
  mensajeSemaforo: string;
  totalCobrado: number;
  porCobrar: number;
  porcentajeCobrado: number;
  flujoCaja: number;
  porCategoria: TotalCategoria[];
  materialesSinPrecio: number;
}

export interface FinanzasObra {
  resumen: ResumenFinanzas;
  gastos: GastoObra[];
  pagos: PagoObra[];
}

export interface GuardarGastoPayload {
  categoria: CategoriaGasto;
  concepto: string;
  proveedorNombre: string;
  proveedorDocumento: string | null;
  numeroSoporte: string;
  /** El proveedor no entregó factura: CIVIX genera el documento soporte (solo al registrar). */
  soporteInterno: boolean;
  fechaGasto: string;
  valorBase: number;
  valorIva: number;
  observacion: string | null;
}

export interface GuardarPagoPayload {
  tipo: TipoPago;
  valor: number;
  fechaPago: string;
  medioPago: MedioPago;
  referencia: string | null;
  observacion: string | null;
}
