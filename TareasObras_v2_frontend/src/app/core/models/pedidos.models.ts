export type TipoLineaPedido = 1 | 2 | 3 | 4 | 5;
export const TIPO_LINEA_PEDIDO = {
  Accesorio: 1 as TipoLineaPedido,
  Barra: 2 as TipoLineaPedido,
  Vidrio: 3 as TipoLineaPedido,
  Chapa: 4 as TipoLineaPedido,
  Otro: 5 as TipoLineaPedido,
};

export type EstadoPedido = 0 | 1 | 2 | 3 | 4;
export const ESTADO_PEDIDO = {
  Borrador: 0 as EstadoPedido,
  Enviado: 1 as EstadoPedido,
  RecibidoParcial: 2 as EstadoPedido,
  Recibido: 3 as EstadoPedido,
  Cancelado: 4 as EstadoPedido,
};

export type UnidadPrecioPedido = 1 | 2 | 3 | 4;
export const UNIDAD_PRECIO_PEDIDO = {
  PorUnidad: 1 as UnidadPrecioPedido,
  PorMetroLineal: 2 as UnidadPrecioPedido,
  PorMetroCuadrado: 3 as UnidadPrecioPedido,
  PorKg: 4 as UnidadPrecioPedido,
};

export interface FamiliaMaterialDto {
  id: string;
  codigo: string;
  nombre: string;
  descripcion?: string;
  familiaPadreId?: string;
  familiaPadreNombre?: string;
  tipoComportamiento: TipoLineaPedido;
  tipoComportamientoNombre: string;
  materialDefecto?: string;
  unidadDefecto: string;
  unidadPrecioDefecto: UnidadPrecioPedido;
  permiteAcabado: boolean;
  permiteBicolor: boolean;
  esOptimizableCorte: boolean;
  activa: boolean;
  orden: number;
}

export interface AcabadoDto {
  id: string;
  codigo: string;
  nombre: string;
  grupo: number;
  grupoNombre: string;
  colorHex?: string;
  incrementoPorcentaje?: number;
  activo: boolean;
}

export interface AdjuntoLineaPedidoDto {
  id: string;
  lineaPedidoId: string;
  tipoOrigen: number;
  tipoOrigenNombre: string;
  nombreArchivoOriginal: string;
  mimeType: string;
  archivoOriginalUrl?: string;
  geometriaJson?: string;
  svgLimpio?: string;
  referenciaCara?: string;
  observaciones?: string;
  createdAt: string;
}

export interface LineaPedidoDto {
  id: string;
  pedidoId: string;
  orden: number;
  familiaMaterialId: string;
  familiaCodigo: string;
  familiaNombre: string;
  familiaPermiteAcabado: boolean;
  familiaPermiteBicolor: boolean;
  tipo: TipoLineaPedido;
  tipoNombre: string;
  articuloCatalogoId?: string;
  referencia?: string;
  descripcion: string;
  material?: string;
  acabadoId?: string;
  acabadoTexto?: string;
  acabadoColorHex?: string;
  acabadoInteriorId?: string;
  acabadoInteriorTexto?: string;
  acabadoInteriorColorHex?: string;
  cantidad: number;
  cantidadRecibida: number;
  unidad: string;
  largoMm?: number;
  anchoMm?: number;
  altoMm?: number;
  espesorMm?: number;
  pesoUnitarioKg?: number;
  pesoTotalKg?: number;
  precioUnitario?: number;
  unidadPrecio: UnidadPrecioPedido;
  unidadPrecioNombre: string;
  lineaPartidaId?: string;
  tieneFormaEspecial: boolean;
  formaTipo?: string;
  observaciones?: string;
  metrosLinealesTotales?: number;
  metrosCuadradosUnitarios?: number;
  metrosCuadradosTotales?: number;
  importeEstimado?: number;
  adjuntos: AdjuntoLineaPedidoDto[];
}

export interface PedidoListDto {
  id: string;
  numero: string;
  obraId?: string;
  obraCodigo?: string;
  obraNombre?: string;
  proveedorId?: string;
  proveedorNombre?: string;
  estado: EstadoPedido;
  estadoNombre: string;
  origen: number;
  fechaPedido: string;
  fechaEntregaPrevista?: string;
  fechaRecepcion?: string;
  referenciaProveedor?: string;
  totalLineas: number;
  totalEstimado: number;
  porcentajeRecepcion: number;
  estaRetrasado: boolean;
  createdBy?: string;
  createdAt: string;
}

export interface PedidoDetailDto {
  id: string;
  numero: string;
  obraId?: string;
  obraCodigo?: string;
  obraNombre?: string;
  proveedorId?: string;
  proveedorNombre?: string;
  estado: EstadoPedido;
  estadoNombre: string;
  origen: number;
  fechaPedido: string;
  fechaEntregaPrevista?: string;
  fechaRecepcion?: string;
  direccionEntrega?: string;
  referenciaProveedor?: string;
  observaciones?: string;
  totalEstimado: number;
  porcentajeRecepcion: number;
  tienePendientes: boolean;
  puedeEditar: boolean;
  createdBy?: string;
  createdAt: string;
  lineas: LineaPedidoDto[];
}

export interface CreatePedidoRequest {
  obraId?: string | null;
  proveedorId?: string | null;
  fechaPedido?: string | null;
  fechaEntregaPrevista?: string | null;
  direccionEntrega?: string | null;
  referenciaProveedor?: string | null;
  observaciones?: string | null;
  origen?: number;
}

export interface UpdatePedidoRequest {
  id: string;
  obraId?: string | null;
  proveedorId?: string | null;
  fechaPedido: string;
  fechaEntregaPrevista?: string | null;
  direccionEntrega?: string | null;
  referenciaProveedor?: string | null;
  observaciones?: string | null;
}

export interface SaveLineaPedidoRequest {
  familiaMaterialId: string;
  descripcion: string;
  cantidad: number;
  unidad?: string | null;
  articuloCatalogoId?: string | null;
  referencia?: string | null;
  material?: string | null;
  acabadoId?: string | null;
  acabadoTexto?: string | null;
  acabadoInteriorId?: string | null;
  acabadoInteriorTexto?: string | null;
  largoMm?: number | null;
  anchoMm?: number | null;
  altoMm?: number | null;
  espesorMm?: number | null;
  pesoUnitarioKg?: number | null;
  pesoTotalKg?: number | null;
  precioUnitario?: number | null;
  unidadPrecio?: UnidadPrecioPedido | null;
  lineaPartidaId?: string | null;
  tieneFormaEspecial?: boolean;
  formaTipo?: string | null;
  observaciones?: string | null;
  orden?: number | null;
}

export interface UploadAdjuntoResultDto {
  adjunto: AdjuntoLineaPedidoDto;
  dxfAnchoMm?: number;
  dxfAltoMm?: number;
  medidasActualizadasEnLinea: boolean;
}

export interface LineaRecepcionRequest {
  lineaPedidoId: string;
  cantidadRecibidaAhora: number;
  precioUnitarioReal?: number | null;
}

export interface RegistrarRecepcionRequest {
  fechaRecepcion?: string | null;
  numeroAlbaran?: string | null;
  observaciones?: string | null;
  imputarMaterialObra: boolean;
  lineas: LineaRecepcionRequest[];
}

export interface RecepcionResultadoDto {
  pedido: PedidoDetailDto;
  lineasActualizadas: number;
  materialesImputados: number;
}

export interface VerticeCroquisDto {
  x: number;
  y: number;
}

export interface GeometriaCroquisDto {
  tipoForma: string;
  anchoMm: number;
  altoMm: number;
  vertices: VerticeCroquisDto[];
  cerrado: boolean;
  avisos?: string[];
  notasDetectadas?: string | null;
}

export interface AnalizarCroquisIaResultDto {
  adjunto: AdjuntoLineaPedidoDto;
  geometria: GeometriaCroquisDto;
  medidasActualizadasEnLinea: boolean;
  usadoModoRespaldo: boolean;
}
