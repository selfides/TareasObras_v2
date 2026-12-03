using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.Pedidos.DTOs;

public record AdjuntoLineaPedidoDto(
    Guid Id,
    Guid LineaPedidoId,
    TipoOrigenAdjunto TipoOrigen,
    string TipoOrigenNombre,
    string NombreArchivoOriginal,
    string MimeType,
    string? ArchivoOriginalUrl,
    string? GeometriaJson,
    string? SvgLimpio,
    string? ReferenciaCara,
    string? Observaciones,
    DateTime CreatedAt);

public record LineaPedidoDto(
    Guid Id,
    Guid PedidoId,
    int Orden,
    Guid FamiliaMaterialId,
    string FamiliaCodigo,
    string FamiliaNombre,
    bool FamiliaPermiteAcabado,
    bool FamiliaPermiteBicolor,
    TipoLineaPedido Tipo,
    string TipoNombre,
    Guid? ArticuloCatalogoId,
    string? Referencia,
    string Descripcion,
    string? Material,
    Guid? AcabadoId,
    string? AcabadoTexto,
    string? AcabadoColorHex,
    Guid? AcabadoInteriorId,
    string? AcabadoInteriorTexto,
    string? AcabadoInteriorColorHex,
    decimal Cantidad,
    decimal CantidadRecibida,
    string Unidad,
    decimal? LargoMm,
    decimal? AnchoMm,
    decimal? AltoMm,
    decimal? EspesorMm,
    decimal? PesoUnitarioKg,
    decimal? PesoTotalKg,
    decimal? PrecioUnitario,
    UnidadPrecioPedido UnidadPrecio,
    string UnidadPrecioNombre,
    Guid? LineaPartidaId,
    bool TieneFormaEspecial,
    string? FormaTipo,
    string? Observaciones,
    decimal? MetrosLinealesTotales,
    decimal? MetrosCuadradosUnitarios,
    decimal? MetrosCuadradosTotales,
    decimal? ImporteEstimado,
    List<AdjuntoLineaPedidoDto> Adjuntos);

public record PedidoListDto(
    Guid Id,
    string Numero,
    Guid? ObraId,
    string? ObraCodigo,
    string? ObraNombre,
    Guid? ProveedorId,
    string? ProveedorNombre,
    EstadoPedido Estado,
    string EstadoNombre,
    OrigenPedido Origen,
    DateTime FechaPedido,
    DateTime? FechaEntregaPrevista,
    DateTime? FechaRecepcion,
    string? ReferenciaProveedor,
    int TotalLineas,
    decimal TotalEstimado,
    decimal PorcentajeRecepcion,
    bool EstaRetrasado,
    string? CreatedBy,
    DateTime CreatedAt);

public record PedidoDetailDto(
    Guid Id,
    string Numero,
    Guid? ObraId,
    string? ObraCodigo,
    string? ObraNombre,
    Guid? ProveedorId,
    string? ProveedorNombre,
    EstadoPedido Estado,
    string EstadoNombre,
    OrigenPedido Origen,
    DateTime FechaPedido,
    DateTime? FechaEntregaPrevista,
    DateTime? FechaRecepcion,
    string? DireccionEntrega,
    string? ReferenciaProveedor,
    string? Observaciones,
    decimal TotalEstimado,
    decimal PorcentajeRecepcion,
    bool TienePendientes,
    bool PuedeEditar,
    string? CreatedBy,
    DateTime CreatedAt,
    List<LineaPedidoDto> Lineas);

public record SaveLineaPedidoRequest(
    Guid FamiliaMaterialId,
    string Descripcion,
    decimal Cantidad,
    string? Unidad,
    Guid? ArticuloCatalogoId = null,
    string? Referencia = null,
    string? Material = null,
    Guid? AcabadoId = null,
    string? AcabadoTexto = null,
    Guid? AcabadoInteriorId = null,
    string? AcabadoInteriorTexto = null,
    decimal? LargoMm = null,
    decimal? AnchoMm = null,
    decimal? AltoMm = null,
    decimal? EspesorMm = null,
    decimal? PesoUnitarioKg = null,
    decimal? PesoTotalKg = null,
    decimal? PrecioUnitario = null,
    UnidadPrecioPedido? UnidadPrecio = null,
    Guid? LineaPartidaId = null,
    bool TieneFormaEspecial = false,
    string? FormaTipo = null,
    string? Observaciones = null,
    int? Orden = null);

public record UploadAdjuntoResultDto(
    AdjuntoLineaPedidoDto Adjunto,
    decimal? DxfAnchoMm,
    decimal? DxfAltoMm,
    bool MedidasActualizadasEnLinea);

public record LineaRecepcionRequest(
    Guid LineaPedidoId,
    decimal CantidadRecibidaAhora,
    decimal? PrecioUnitarioReal = null);

public record RegistrarRecepcionRequest(
    DateTime? FechaRecepcion,
    string? NumeroAlbaran,
    string? Observaciones,
    bool ImputarMaterialObra,
    List<LineaRecepcionRequest> Lineas);

public record RecepcionResultadoDto(
    PedidoDetailDto Pedido,
    int LineasActualizadas,
    int MaterialesImputados);

public record VerticeCroquisDto(double X, double Y);

public record GeometriaCroquisDto(
    string TipoForma,
    decimal AnchoMm,
    decimal AltoMm,
    List<VerticeCroquisDto> Vertices,
    bool Cerrado = true,
    List<string>? Avisos = null,
    string? NotasDetectadas = null);

public record AnalizarCroquisIaResultDto(
    AdjuntoLineaPedidoDto Adjunto,
    GeometriaCroquisDto Geometria,
    bool MedidasActualizadasEnLinea,
    bool UsadoModoRespaldo);
