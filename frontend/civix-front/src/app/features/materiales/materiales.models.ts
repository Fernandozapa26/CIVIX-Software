/** Estados de un material en una obra (dbo.ObraMateriales.Estado). */
export type EstadoMaterial = 'Pedido' | 'En bodega' | 'Retirado';

/** Estados que el usuario puede elegir; "Retirado" lo asigna el sistema. */
export const ESTADOS_SELECCIONABLES: readonly EstadoMaterial[] = ['Pedido', 'En bodega'];

/** Material del catálogo (GET /api/materiales). */
export interface Material {
  id: number;
  nombre: string;
  unidadMedida: string;
  descripcion: string | null;
  /** Precio unitario de referencia en pesos (COP). */
  precioUnitario: number;
  activo: boolean;
}

/** Cuerpo de POST/PUT /api/materiales. */
export interface MaterialPayload {
  nombre: string;
  unidadMedida: string;
  descripcion: string | null;
  precioUnitario: number;
}

/** Material registrado en una obra (GET /api/obras/{obraId}/materiales). */
export interface ObraMaterial {
  id: number;
  obraId: number;
  obraNombre: string;
  materialId: number;
  materialNombre: string;
  unidadMedida: string;
  cotizacionId: number | null;
  cotizacionNumero: string | null;
  cantidad: number;
  cantidadRetirada: number;
  cantidadDisponible: number;
  /** Precio unitario de esta compra (por defecto, el del catálogo). */
  precioUnitario: number;
  /** Cantidad × precio unitario. */
  costoTotal: number;
  /** Solo al registrar o editar: aviso si con este material se supera el presupuesto. */
  advertenciaPresupuesto: string | null;
  estado: EstadoMaterial;
  fechaRegistro: string;
  registradoPor: string;
  totalRetiros: number;
}

/** Cuerpo de POST /api/obras/{obraId}/materiales. */
export interface RegistrarObraMaterialPayload {
  materialId: number;
  cantidad: number;
  estado: EstadoMaterial;
  cotizacionId: number | null;
  /** Si es null, el API usa el precio del catálogo (al registrar) o conserva el actual (al editar). */
  precioUnitario: number | null;
}

/** Cuerpo de PUT /api/obras/{obraId}/materiales/{id}. */
export type ActualizarObraMaterialPayload = Omit<RegistrarObraMaterialPayload, 'materialId'>;

/** Retiro de bodega (GET /api/retiros-material?obraId=). */
export interface RetiroMaterial {
  id: number;
  obraMaterialId: number;
  materialNombre: string;
  unidadMedida: string;
  obraOrigenId: number;
  obraOrigenNombre: string;
  obraDestinoId: number;
  obraDestinoNombre: string;
  cantidad: number;
  retiradoPor: string;
  registradoPor: string;
  fechaRetiro: string;
  observacion: string | null;
}

/** Cuerpo de POST /api/retiros-material. */
export interface RegistrarRetiroPayload {
  obraMaterialId: number;
  cantidad: number;
  retiradoPor: string;
  obraDestinoId: number;
  observacion: string | null;
}

/** Opción del selector de obras (GET /api/catalogos/obras). */
export interface ObraOpcion {
  id: number;
  nombre: string;
  estado: string;
  ubicacion: string | null;
}

/** Opción del selector de cotizaciones (GET /api/catalogos/cotizaciones). */
export interface CotizacionOpcion {
  id: number;
  numero: string;
  fecha: string;
  total: number;
  estado: string;
}

/** Control financiero de la obra (GET /api/obras/{obraId}/materiales/resumen-financiero). */
export interface ResumenFinancieroObra {
  obraId: number;
  /** Presupuesto de la obra; al aprobar la cotización toma su total. */
  presupuesto: number;
  cotizacionId: number | null;
  cotizacionNumero: string | null;
  /** Costo de todos los materiales registrados, desde que se piden. */
  ejecutado: number;
  /** Gastos de la obra distintos de los materiales (módulo Finanzas). */
  otrosGastos: number;
  /** Materiales + otros gastos. */
  ejecutadoTotal: number;
  /** Presupuesto − ejecutado total. Negativo cuando hay sobrecosto. */
  saldo: number;
  porcentajeEjecutado: number;
  excedido: boolean;
  materialesSinPrecio: number;
}

/** Respuesta de las operaciones que guardan: { mensaje, datos }. */
export interface RespuestaGuardado<T> {
  mensaje: string;
  datos: T;
}
