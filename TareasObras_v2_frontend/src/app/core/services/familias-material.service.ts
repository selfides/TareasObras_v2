import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { FamiliaMaterialDto } from '../models/pedidos.models';

const API = '/api/familias-material';

@Injectable({ providedIn: 'root' })
export class FamiliasMaterialService {
  private http = inject(HttpClient);

  getAll(soloActivas = true) {
    const params = new HttpParams().set('soloActivas', String(soloActivas));
    return this.http.get<FamiliaMaterialDto[]>(API, { params });
  }

  create(data: Partial<FamiliaMaterialDto>) {
    return this.http.post<FamiliaMaterialDto>(API, data);
  }

  update(id: string, data: Partial<FamiliaMaterialDto>) {
    return this.http.put<FamiliaMaterialDto>(`${API}/${id}`, { ...data, id });
  }

  delete(id: string) {
    return this.http.delete(`${API}/${id}`);
  }
}
