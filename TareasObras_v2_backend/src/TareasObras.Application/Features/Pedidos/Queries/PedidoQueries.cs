using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Application.Features.Pedidos.DTOs;
using TareasObras.Domain.Entities;
using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.Pedidos.Queries;

public record GetPedidosQuery(
    Guid? ObraId = null,
    bool SoloStock = false,
    Guid? ProveedorId = null,
    EstadoPedido? Estado = null,
    string? Search = null) : IRequest<IEnumerable<PedidoListDto>>;

public record GetPedidoByIdQuery(Guid Id) : IRequest<PedidoDetailDto?>;

public record GetPedidosByObraQuery(Guid ObraId) : IRequest<IEnumerable<PedidoListDto>>;

internal static class PedidoMapper
{
    public static PedidoListDto ToListDto(Pedido p)
    {
        var hoy = DateTime.UtcNow.Date;
        var retrasado = p.FechaEntregaPrevista.HasValue
            && p.FechaEntregaPrevista.Value.Date < hoy
            && p.Estado is EstadoPedido.Enviado or EstadoPedido.RecibidoParcial;

        return new PedidoListDto(
            p.Id,
            p.Numero,
            p.ObraId,
            p.Obra?.Codigo,
            p.Obra?.Nombre,
            p.ProveedorId,
            p.Proveedor?.Nombre,
            p.Estado,
            EstadoNombre(p.Estado),
            p.Origen,
            p.FechaPedido,
            p.FechaEntregaPrevista,
            p.FechaRecepcion,
            p.ReferenciaProveedor,
            p.Lineas.Count(l => !l.IsDeleted),
            p.TotalEstimado,
            p.PorcentajeRecepcion,
            retrasado,
            p.CreatedBy,
            p.CreatedAt);
    }

    public static PedidoDetailDto ToDetailDto(Pedido p, ICurrentUserService currentUser)
    {
        var esOperario = string.Equals(currentUser.Role, "Operario", StringComparison.OrdinalIgnoreCase);
        var puedeEditar = !esOperario
            ? p.Estado is EstadoPedido.Borrador or EstadoPedido.Enviado
            : p.Estado == EstadoPedido.Borrador && string.Equals(p.CreatedBy, currentUser.UserName, StringComparison.OrdinalIgnoreCase);

        return new PedidoDetailDto(
            p.Id,
            p.Numero,
            p.ObraId,
            p.Obra?.Codigo,
            p.Obra?.Nombre,
            p.ProveedorId,
            p.Proveedor?.Nombre,
            p.Estado,
            EstadoNombre(p.Estado),
            p.Origen,
            p.FechaPedido,
            p.FechaEntregaPrevista,
            p.FechaRecepcion,
            p.DireccionEntrega,
            p.ReferenciaProveedor,
            p.Observaciones,
            p.TotalEstimado,
            p.PorcentajeRecepcion,
            p.TienePendientes,
            puedeEditar,
            p.CreatedBy,
            p.CreatedAt,
            p.Lineas
                .Where(l => !l.IsDeleted)
                .OrderBy(l => l.Orden)
                .ThenBy(l => l.CreatedAt)
                .Select(ToLineaDto)
                .ToList());
    }

    public static LineaPedidoDto ToLineaDto(LineaPedido l) => new(
        l.Id,
        l.PedidoId,
        l.Orden,
        l.FamiliaMaterialId,
        l.FamiliaMaterial?.Codigo ?? string.Empty,
        l.FamiliaMaterial?.Nombre ?? string.Empty,
        l.FamiliaMaterial?.PermiteAcabado ?? true,
        l.FamiliaMaterial?.PermiteBicolor ?? false,
        l.Tipo,
        l.Tipo.ToString(),
        l.ArticuloCatalogoId,
        l.Referencia,
        l.Descripcion,
        l.Material,
        l.AcabadoId,
        l.AcabadoTexto ?? l.Acabado?.Nombre,
        l.Acabado?.ColorHex,
        l.AcabadoInteriorId,
        l.AcabadoInteriorTexto ?? l.AcabadoInterior?.Nombre,
        l.AcabadoInterior?.ColorHex,
        l.Cantidad,
        l.CantidadRecibida,
        l.Unidad,
        l.LargoMm,
        l.AnchoMm,
        l.AltoMm,
        l.EspesorMm,
        l.PesoUnitarioKg,
        l.PesoTotalKg,
        l.PrecioUnitario,
        l.UnidadPrecio,
        UnidadPrecioNombre(l.UnidadPrecio),
        l.LineaPartidaId,
        l.TieneFormaEspecial,
        l.FormaTipo,
        l.Observaciones,
        l.MetrosLinealesTotales,
        l.MetrosCuadradosUnitarios,
        l.MetrosCuadradosTotales,
        l.ImporteEstimado,
        l.Adjuntos
            .Where(a => !a.IsDeleted)
            .OrderBy(a => a.CreatedAt)
            .Select(ToAdjuntoDto)
            .ToList());

    public static AdjuntoLineaPedidoDto ToAdjuntoDto(AdjuntoLineaPedido a) => new(
        a.Id,
        a.LineaPedidoId,
        a.TipoOrigen,
        a.TipoOrigen.ToString(),
        a.NombreArchivoOriginal,
        a.MimeType,
        a.ArchivoOriginalUrl,
        a.GeometriaJson,
        a.SvgLimpio,
        a.ReferenciaCara,
        a.Observaciones,
        a.CreatedAt);

    public static string EstadoNombre(EstadoPedido e) => e switch
    {
        EstadoPedido.Borrador => "Borrador",
        EstadoPedido.Enviado => "Enviado",
        EstadoPedido.RecibidoParcial => "Recibido parcial",
        EstadoPedido.Recibido => "Recibido",
        EstadoPedido.Cancelado => "Cancelado",
        _ => e.ToString()
    };

    public static string UnidadPrecioNombre(UnidadPrecioPedido u) => u switch
    {
        UnidadPrecioPedido.PorUnidad => "€/ud",
        UnidadPrecioPedido.PorMetroLineal => "€/ml",
        UnidadPrecioPedido.PorMetroCuadrado => "€/m²",
        UnidadPrecioPedido.PorKg => "€/kg",
        _ => "€/ud"
    };
}

public class GetPedidosQueryHandler : IRequestHandler<GetPedidosQuery, IEnumerable<PedidoListDto>>
{
    private readonly IUnitOfWork _uow;
    public GetPedidosQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<PedidoListDto>> Handle(GetPedidosQuery req, CancellationToken ct)
    {
        var pedidos = await _uow.Pedidos.GetFilteredAsync(
            req.ObraId, req.SoloStock, req.ProveedorId, req.Estado, req.Search, null, ct);
        return pedidos.Select(PedidoMapper.ToListDto);
    }
}

public class GetPedidosByObraQueryHandler : IRequestHandler<GetPedidosByObraQuery, IEnumerable<PedidoListDto>>
{
    private readonly IUnitOfWork _uow;
    public GetPedidosByObraQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<PedidoListDto>> Handle(GetPedidosByObraQuery req, CancellationToken ct)
    {
        var pedidos = await _uow.Pedidos.GetFilteredAsync(obraId: req.ObraId, ct: ct);
        return pedidos.Select(PedidoMapper.ToListDto);
    }
}

public class GetPedidoByIdQueryHandler : IRequestHandler<GetPedidoByIdQuery, PedidoDetailDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public GetPedidoByIdQueryHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<PedidoDetailDto?> Handle(GetPedidoByIdQuery req, CancellationToken ct)
    {
        var pedido = await _uow.Pedidos.GetByIdWithDetailsAsync(req.Id, ct);
        return pedido is null ? null : PedidoMapper.ToDetailDto(pedido, _currentUser);
    }
}
