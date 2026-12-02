import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import {
  CreatePedidoRequest,
  EstadoPedido,
  LineaPedidoDto,
  PedidoDetailDto,
  PedidoListDto,
  SaveLineaPedidoRequest,
  UpdatePedidoRequest,
  UploadAdjuntoResultDto,
} from '../models/pedidos.models';

const API = '/api/pedidos';

@Injectable({ providedIn: 'root' })
export class PedidosService {
  private http = inject(HttpClient);

  getAll(filters?: {
    obraId?: string | null;
    soloStock?: boolean;
    proveedorId?: string | null;
    estado?: EstadoPedido | null;
    search?: string | null;
  }) {
    let params = new HttpParams();
    if (filters?.obraId) params = params.set('obraId', filters.obraId);
    if (filters?.soloStock) params = params.set('soloStock', 'true');
    if (filters?.proveedorId) params = params.set('proveedorId', filters.proveedorId);
    if (filters?.estado !== null && filters?.estado !== undefined) {
      params = params.set('estado', String(filters.estado));
    }
    if (filters?.search?.trim()) params = params.set('search', filters.search.trim());
    return this.http.get<PedidoListDto[]>(API, { params });
  }

  getByObra(obraId: string) {
    return this.http.get<PedidoListDto[]>(`${API}/obra/${obraId}`);
  }

  getById(id: string) {
    return this.http.get<PedidoDetailDto>(`${API}/${id}`);
  }

  create(req: CreatePedidoRequest) {
    return this.http.post<PedidoDetailDto>(API, req);
  }

  update(id: string, req: UpdatePedidoRequest) {
    return this.http.put<PedidoDetailDto>(`${API}/${id}`, { ...req, id });
  }

  delete(id: string) {
    return this.http.delete(`${API}/${id}`);
  }

  cambiarEstado(id: string, nuevoEstado: EstadoPedido) {
    return this.http.patch<PedidoDetailDto>(`${API}/${id}/estado`, { nuevoEstado });
  }

  addLinea(pedidoId: string, linea: SaveLineaPedidoRequest) {
    return this.http.post<LineaPedidoDto>(`${API}/${pedidoId}/lineas`, linea);
  }

  updateLinea(pedidoId: string, lineaId: string, linea: SaveLineaPedidoRequest) {
    return this.http.put<LineaPedidoDto>(`${API}/${pedidoId}/lineas/${lineaId}`, linea);
  }

  deleteLinea(pedidoId: string, lineaId: string) {
    return this.http.delete(`${API}/${pedidoId}/lineas/${lineaId}`);
  }

  duplicarLinea(pedidoId: string, lineaId: string) {
    return this.http.post<LineaPedidoDto>(`${API}/${pedidoId}/lineas/${lineaId}/duplicar`, {});
  }

  uploadAdjunto(
    pedidoId: string,
    lineaId: string,
    file: File,
    referenciaCara?: string,
    observaciones?: string,
    aplicarMedidasDxf = true
  ) {
    const fd = new FormData();
    fd.append('file', file);
    if (referenciaCara?.trim()) fd.append('referenciaCara', referenciaCara.trim());
    if (observaciones?.trim()) fd.append('observaciones', observaciones.trim());
    fd.append('aplicarMedidasDxf', String(aplicarMedidasDxf));
    return this.http.post<UploadAdjuntoResultDto>(
      `${API}/${pedidoId}/lineas/${lineaId}/adjuntos`,
      fd
    );
  }

  getAdjuntoArchivoUrl(pedidoId: string, lineaId: string, adjuntoId: string) {
    return `${API}/${pedidoId}/lineas/${lineaId}/adjuntos/${adjuntoId}/archivo`;
  }

  downloadAdjuntoBlob(pedidoId: string, lineaId: string, adjuntoId: string) {
    return this.http.get(this.getAdjuntoArchivoUrl(pedidoId, lineaId, adjuntoId), {
      responseType: 'blob',
    });
  }

  deleteAdjunto(pedidoId: string, lineaId: string, adjuntoId: string) {
    return this.http.delete(`${API}/${pedidoId}/lineas/${lineaId}/adjuntos/${adjuntoId}`);
  }
}
