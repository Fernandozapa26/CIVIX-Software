import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { Obra, ObraPayload, UsuarioOpcion } from './obra.model';

const API_URL = `${environment.apiUrl}/obras`;

@Injectable({ providedIn: 'root' })
export class ObrasService {
  private readonly http = inject(HttpClient);

  /** Obras activas o, con archivadas en true, las de "Obras archivadas". */
  listar(archivadas = false): Observable<Obra[]> {
    const params = archivadas ? new HttpParams().set('archivadas', 'true') : undefined;
    return this.http.get<Obra[]>(API_URL, { params });
  }

  /** Pasa la obra a "Obras archivadas" sin borrar su historial. */
  archivar(id: number): Observable<Obra> {
    return this.http.post<Obra>(`${API_URL}/${id}/archivar`, {});
  }

  /** Devuelve una obra archivada a la lista de obras. */
  restaurar(id: number): Observable<Obra> {
    return this.http.post<Obra>(`${API_URL}/${id}/restaurar`, {});
  }

  obtener(id: number): Observable<Obra> {
    return this.http.get<Obra>(`${API_URL}/${id}`);
  }

  crear(obra: ObraPayload): Observable<Obra> {
    return this.http.post<Obra>(API_URL, obra);
  }

  actualizar(id: number, obra: ObraPayload): Observable<Obra> {
    return this.http.put<Obra>(`${API_URL}/${id}`, obra);
  }

  /** Eliminación definitiva: solo obras archivadas y sin historial. */
  eliminar(id: number): Observable<string> {
    return this.http.delete(`${API_URL}/${id}`, { responseType: 'text' });
  }

  /** Usuarios activos con rol Cliente o Ingeniero (selectores del formulario). */
  listarUsuarios(rol: 'Cliente' | 'Ingeniero'): Observable<UsuarioOpcion[]> {
    const params = new HttpParams().set('rol', rol);
    return this.http.get<UsuarioOpcion[]>(`${environment.apiUrl}/catalogos/usuarios`, { params });
  }
}
