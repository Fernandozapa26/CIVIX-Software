/** Estados de una cotización (dbo.Cotizaciones.Estado). */
export type EstadoCotizacion = 'Borrador' | 'Aprobada' | 'Rechazada' | 'Anulada';

/** Fila del listado (GET /api/cotizaciones). */
export interface CotizacionResumen {
  id: number;
  numero: string;
  fecha: string;
  nombreProyecto: string;
  clienteId: number | null;
  clienteNombre: string | null;
  creadoPorUsuarioId: number;
  creadoPor: string;
  estado: EstadoCotizacion;
  activo: boolean;
  total: number;
  cantidadItems: number;
  obraId: number | null;
  obraNombre: string | null;
}

export interface ItemCotizacion {
  id: number;
  concepto: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
}

/** Tipos de contrato: define sobre qué base se liquida el IVA. */
export const TIPOS_CONTRATO = ['Obra con AIU', 'Suministro o servicio'] as const;
export type TipoContrato = (typeof TIPOS_CONTRATO)[number];

/** Cotización completa (GET /api/cotizaciones/{id}). */
export interface CotizacionDetalle extends CotizacionResumen {
  clienteCorreo: string | null;
  ubicacion: string | null;
  descripcion: string | null;
  fechaDecision: string | null;
  decididaPor: string | null;
  items: ItemCotizacion[];
  // Liquidación con AIU e IVA
  tipoContrato: TipoContrato;
  porcentajeAdministracion: number;
  porcentajeImprevistos: number;
  porcentajeUtilidad: number;
  porcentajeIva: number;
  porcentajeRetencion: number;
  costoDirecto: number;
  valorAdministracion: number;
  valorImprevistos: number;
  valorUtilidad: number;
  subtotalAntesIva: number;
  baseIva: number;
  valorIva: number;
  valorRetencion: number;
  valorNeto: number;
  validezDias: number;
  validaHasta: string;
  formaPago: string | null;
  // Datos tributarios del cliente
  clienteTipoDocumento: string | null;
  clienteNumeroDocumento: string | null;
  clienteTelefono: string | null;
}

/** GET y PUT /api/parametros-tributarios. */
export interface ParametrosTributarios {
  porcentajeIva: number;
  porcentajeRetencionConstruccion: number;
  valorUvt: number;
  baseMinimaRetencionUvt: number;
  administracionPorDefecto: number;
  imprevistosPorDefecto: number;
  utilidadPorDefecto: number;
  validezDiasPorDefecto: number;
  baseMinimaRetencionPesos?: number;
  fechaActualizacion?: string | null;
  actualizadoPor?: string | null;
}

/** Cuerpo de POST y PUT /api/cotizaciones. */
export interface GuardarCotizacionPayload {
  nombreProyecto: string;
  clienteId: number;
  fecha: string | null;
  ubicacion: string | null;
  descripcion: string | null;
  items: { concepto: string; cantidad: number; precioUnitario: number }[];
  tipoContrato: TipoContrato;
  porcentajeAdministracion: number;
  porcentajeImprevistos: number;
  porcentajeUtilidad: number;
  porcentajeIva: number;
  aplicaRetencion: boolean;
  validezDias: number;
  formaPago: string | null;
}

/** Cuerpo de POST /api/cotizaciones/{id}/aprobar. */
export interface AprobarCotizacionPayload {
  responsableId: number;
  nombreObra: string | null;
  fechaInicio: string | null;
  fechaFinEstimada: string | null;
}

/** Respuesta de las operaciones que guardan: { mensaje, datos }. */
export interface RespuestaCotizacion {
  mensaje: string;
  datos: CotizacionDetalle;
}
