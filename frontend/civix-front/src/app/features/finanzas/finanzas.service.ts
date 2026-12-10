import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  FinanzasObra,
  GastoObra,
  GuardarGastoPayload,
  GuardarPagoPayload,
  PagoObra,
} from './finanzas.models';

interface RespuestaGuardado<T> {
  mensaje: string;
  datos: T;
}

/** Acceso al API de Finanzas de la obra: resumen, gastos con soporte y pagos del cliente. */
@Injectable({ providedIn: 'root' })
export class FinanzasService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;

  obtener(obraId: number): Observable<FinanzasObra> {
    return this.http.get<FinanzasObra>(`${this.api}/obras/${obraId}/finanzas`);
  }

  // ---------- Gastos ----------

  registrarGasto(obraId: number, datos: GuardarGastoPayload): Observable<GastoObra> {
    return this.http
      .post<RespuestaGuardado<GastoObra>>(`${this.api}/obras/${obraId}/gastos`, datos)
      .pipe(map((r) => r.datos));
  }

  actualizarGasto(obraId: number, id: number, datos: GuardarGastoPayload): Observable<GastoObra> {
    return this.http
      .put<RespuestaGuardado<GastoObra>>(`${this.api}/obras/${obraId}/gastos/${id}`, datos)
      .pipe(map((r) => r.datos));
  }

  eliminarGasto(obraId: number, id: number): Observable<void> {
    return this.http
      .delete(`${this.api}/obras/${obraId}/gastos/${id}`)
      .pipe(map(() => undefined));
  }

  /** Adjunta la factura (PDF, JPG o PNG, máximo 5 MB). */
  subirSoporte(obraId: number, id: number, archivo: File): Observable<void> {
    const datos = new FormData();
    datos.append('archivo', archivo);
    return this.http
      .post(`${this.api}/obras/${obraId}/gastos/${id}/soporte`, datos)
      .pipe(map(() => undefined));
  }

  /** El soporte se descarga con el token (no es un enlace público). */
  descargarSoporte(obraId: number, id: number): Observable<Blob> {
    return this.http.get(`${this.api}/obras/${obraId}/gastos/${id}/soporte`, {
      responseType: 'blob',
    });
  }

  // ---------- Pagos del cliente ----------

  registrarPago(obraId: number, datos: GuardarPagoPayload): Observable<PagoObra> {
    return this.http
      .post<RespuestaGuardado<PagoObra>>(`${this.api}/obras/${obraId}/pagos`, datos)
      .pipe(map((r) => r.datos));
  }

  actualizarPago(obraId: number, id: number, datos: GuardarPagoPayload): Observable<PagoObra> {
    return this.http
      .put<RespuestaGuardado<PagoObra>>(`${this.api}/obras/${obraId}/pagos/${id}`, datos)
      .pipe(map((r) => r.datos));
  }

  eliminarPago(obraId: number, id: number): Observable<void> {
    return this.http
      .delete(`${this.api}/obras/${obraId}/pagos/${id}`)
      .pipe(map(() => undefined));
  }
}
