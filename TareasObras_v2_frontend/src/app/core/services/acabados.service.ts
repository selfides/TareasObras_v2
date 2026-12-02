import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { AcabadoDto } from '../models/pedidos.models';

const API = '/api/acabados';

@Injectable({ providedIn: 'root' })
export class AcabadosService {
  private http = inject(HttpClient);

  getAll(soloActivos = true) {
    const params = new HttpParams().set('soloActivos', String(soloActivos));
    return this.http.get<AcabadoDto[]>(API, { params });
  }

  create(data: Partial<AcabadoDto>) {
    return this.http.post<AcabadoDto>(API, data);
  }

  update(id: string, data: Partial<AcabadoDto>) {
    return this.http.put<AcabadoDto>(`${API}/${id}`, { ...data, id });
  }

  delete(id: string) {
    return this.http.delete(`${API}/${id}`);
  }
}
