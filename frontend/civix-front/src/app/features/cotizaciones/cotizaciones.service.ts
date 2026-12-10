import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  AprobarCotizacionPayload,
  CotizacionDetalle,
  CotizacionResumen,
  EstadoCotizacion,
  GuardarCotizacionPayload,
  ParametrosTributarios,
  RespuestaCotizacion,
  TipoContrato,
} from './cotizaciones.models';

/** Acceso al API de Cotizaciones. */
@Injectable({ providedIn: 'root' })
export class CotizacionesService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiUrl}/cotizaciones`;

  /** Sin estado: todas menos las anuladas. */
  listar(estado: EstadoCotizacion | null): Observable<CotizacionResumen[]> {
    const params = estado ? new HttpParams().set('estado', estado) : undefined;
    return this.http.get<CotizacionResumen[]>(this.api, { params });
  }

  obtener(id: number): Observable<CotizacionDetalle> {
    return this.http.get<CotizacionDetalle>(`${this.api}/${id}`);
  }

  crear(datos: GuardarCotizacionPayload): Observable<CotizacionDetalle> {
    return this.http.post<RespuestaCotizacion>(this.api, datos).pipe(map((r) => r.datos));
  }

  actualizar(id: number, datos: GuardarCotizacionPayload): Observable<CotizacionDetalle> {
    return this.http.put<RespuestaCotizacion>(`${this.api}/${id}`, datos).pipe(map((r) => r.datos));
  }

  /** Borrado lógico: la cotización pasa a "Anulada". */
  anular(id: number): Observable<CotizacionDetalle> {
    return this.http.delete<RespuestaCotizacion>(`${this.api}/${id}`).pipe(map((r) => r.datos));
  }

  /** Solo Administrador. Crea la obra automáticamente. */
  aprobar(id: number, datos: AprobarCotizacionPayload): Observable<CotizacionDetalle> {
    return this.http
      .post<RespuestaCotizacion>(`${this.api}/${id}/aprobar`, datos)
      .pipe(map((r) => r.datos));
  }

  /** Solo Administrador. */
  rechazar(id: number): Observable<CotizacionDetalle> {
    return this.http
      .post<RespuestaCotizacion>(`${this.api}/${id}/rechazar`, {})
      .pipe(map((r) => r.datos));
  }

  // ---------- Parámetros tributarios ----------

  obtenerParametros(): Observable<ParametrosTributarios> {
    return this.http.get<ParametrosTributarios>(`${environment.apiUrl}/parametros-tributarios`);
  }

  /** Solo Administrador. */
  actualizarParametros(datos: ParametrosTributarios): Observable<ParametrosTributarios> {
    return this.http
      .put<{ mensaje: string; datos: ParametrosTributarios }>(
        `${environment.apiUrl}/parametros-tributarios`,
        datos,
      )
      .pipe(map((r) => r.datos));
  }
}

/** Datos con los que se liquida una cotización (los mismos que usa el backend). */
export interface CondicionesLiquidacion {
  tipoContrato: TipoContrato;
  porcentajeAdministracion: number;
  porcentajeImprevistos: number;
  porcentajeUtilidad: number;
  porcentajeIva: number;
  porcentajeRetencion: number;
  baseMinimaRetencion: number;
}

export interface Liquidacion {
  costoDirecto: number;
  valorAdministracion: number;
  valorImprevistos: number;
  valorUtilidad: number;
  subtotalAntesIva: number;
  baseIva: number;
  valorIva: number;
  total: number;
  valorRetencion: number;
  valorNeto: number;
}

/**
 * Liquidación en vivo, idéntica a CalculadoraCotizacion del backend:
 * CD + A + I + U; IVA sobre la utilidad ("Obra con AIU", Decreto 1372 de 1992, art. 3)
 * o sobre el subtotal ("Suministro o servicio"); retención estimada sobre el subtotal.
 */
export function liquidarCotizacion(
  items: { cantidad: number; precioUnitario: number }[],
  c: CondicionesLiquidacion,
): Liquidacion {
  const costoDirecto = items.reduce(
    (suma, i) => suma + redondear2(Number(i.cantidad || 0) * Number(i.precioUnitario || 0)),
    0,
  );
  const pct = (valor: number, porcentaje: number) => redondear2((valor * Number(porcentaje || 0)) / 100);

  const valorAdministracion = pct(costoDirecto, c.porcentajeAdministracion);
  const valorImprevistos = pct(costoDirecto, c.porcentajeImprevistos);
  const valorUtilidad = pct(costoDirecto, c.porcentajeUtilidad);
  const subtotalAntesIva = redondear2(
    costoDirecto + valorAdministracion + valorImprevistos + valorUtilidad,
  );
  const baseIva = c.tipoContrato === 'Obra con AIU' ? valorUtilidad : subtotalAntesIva;
  const valorIva = pct(baseIva, c.porcentajeIva);
  const total = redondear2(subtotalAntesIva + valorIva);
  const valorRetencion =
    c.porcentajeRetencion > 0 && subtotalAntesIva >= c.baseMinimaRetencion
      ? pct(subtotalAntesIva, c.porcentajeRetencion)
      : 0;

  return {
    costoDirecto,
    valorAdministracion,
    valorImprevistos,
    valorUtilidad,
    subtotalAntesIva,
    baseIva,
    valorIva,
    total,
    valorRetencion,
    valorNeto: redondear2(total - valorRetencion),
  };
}

function redondear2(valor: number): number {
  return Math.round((valor + Number.EPSILON) * 100) / 100;
}

/** Pesos colombianos sin decimales: $ 1.234.567 */
export function formatearPesos(valor: number): string {
  return valor.toLocaleString('es-CO', {
    style: 'currency',
    currency: 'COP',
    maximumFractionDigits: 0,
  });
}

/** Fecha ISO (aaaa-mm-dd o con hora) como dd/mm/aaaa. */
export function formatearFechaCorta(iso: string | null): string {
  if (!iso) {
    return '';
  }

  const [anio, mes, dia] = iso.slice(0, 10).split('-');
  return `${dia}/${mes}/${anio}`;
}
