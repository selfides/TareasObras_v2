import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ConfiguracionEmpresaDto {
  id?: string | null;
  nombreComercial: string;
  razonSocial?: string | null;
  cifNif?: string | null;
  direccion?: string | null;
  codigoPostal?: string | null;
  poblacion?: string | null;
  provincia?: string | null;
  direccionCompleta?: string | null;
  telefono?: string | null;
  email?: string | null;
  web?: string | null;
  direccionTallerEntrega?: string | null;
  direccionEntregaDefecto?: string | null;
  notasPiePedido?: string | null;
  tieneLogo: boolean;
  logoDataUrl?: string | null;
}

export interface UpdateConfiguracionEmpresaRequest {
  nombreComercial: string;
  razonSocial?: string | null;
  cifNif?: string | null;
  direccion?: string | null;
  codigoPostal?: string | null;
  poblacion?: string | null;
  provincia?: string | null;
  telefono?: string | null;
  email?: string | null;
  web?: string | null;
  direccionTallerEntrega?: string | null;
  notasPiePedido?: string | null;
}

const API = '/api/configuracion/empresa';

@Injectable({ providedIn: 'root' })
export class ConfiguracionEmpresaService {
  private http = inject(HttpClient);

  get(): Observable<ConfiguracionEmpresaDto> {
    return this.http.get<ConfiguracionEmpresaDto>(API);
  }

  update(req: UpdateConfiguracionEmpresaRequest): Observable<ConfiguracionEmpresaDto> {
    return this.http.put<ConfiguracionEmpresaDto>(API, req);
  }

  uploadLogo(file: File): Observable<ConfiguracionEmpresaDto> {
    const fd = new FormData();
    fd.append('file', file);
    return this.http.post<ConfiguracionEmpresaDto>(`${API}/logo`, fd);
  }

  deleteLogo(): Observable<ConfiguracionEmpresaDto> {
    return this.http.delete<ConfiguracionEmpresaDto>(`${API}/logo`);
  }
}
