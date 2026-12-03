using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Application.Features.Pedidos.DTOs;
using TareasObras.Application.Features.Pedidos.Queries;
using TareasObras.Domain.Entities;
using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.Pedidos.Commands;

// ─── Commands ───────────────────────────────────────────────────────────────

public record CreatePedidoCommand(
    Guid? ObraId,
    Guid? ProveedorId,
    DateTime? FechaPedido,
    DateTime? FechaEntregaPrevista,
    string? DireccionEntrega,
    string? ReferenciaProveedor,
    string? Observaciones,
    OrigenPedido Origen = OrigenPedido.Manual) : IRequest<PedidoDetailDto>;

public record UpdatePedidoCommand(
    Guid Id,
    Guid? ObraId,
    Guid? ProveedorId,
    DateTime FechaPedido,
    DateTime? FechaEntregaPrevista,
    string? DireccionEntrega,
    string? ReferenciaProveedor,
    string? Observaciones) : IRequest<PedidoDetailDto?>;

public record DeletePedidoCommand(Guid Id) : IRequest<bool>;

public record CambiarEstadoPedidoCommand(Guid Id, EstadoPedido NuevoEstado) : IRequest<PedidoDetailDto?>;

public record AddLineaPedidoCommand(Guid PedidoId, SaveLineaPedidoRequest Linea) : IRequest<LineaPedidoDto>;

public record UpdateLineaPedidoCommand(Guid PedidoId, Guid LineaId, SaveLineaPedidoRequest Linea) : IRequest<LineaPedidoDto?>;

public record DeleteLineaPedidoCommand(Guid PedidoId, Guid LineaId) : IRequest<bool>;

public record DuplicarLineaPedidoCommand(Guid PedidoId, Guid LineaId) : IRequest<LineaPedidoDto?>;

public record AddAdjuntoLineaPedidoCommand(
    Guid PedidoId,
    Guid LineaId,
    Stream FileStream,
    string FileName,
    string MimeType,
    string? ReferenciaCara,
    string? Observaciones,
    bool AplicarMedidasDxf = true) : IRequest<UploadAdjuntoResultDto>;

public record DeleteAdjuntoLineaPedidoCommand(Guid PedidoId, Guid LineaId, Guid AdjuntoId) : IRequest<bool>;

// ─── Permisos Helper ────────────────────────────────────────────────────────

internal static class PedidoPermissionGuard
{
    public static void EnsureCanEditPedido(Pedido pedido, ICurrentUserService user)
    {
        var esOperario = string.Equals(user.Role, "Operario", StringComparison.OrdinalIgnoreCase);
        if (esOperario)
        {
            if (pedido.Estado != EstadoPedido.Borrador)
                throw new UnauthorizedAccessException("Los operarios solo pueden modificar pedidos en estado Borrador.");
            if (!string.Equals(pedido.CreatedBy, user.UserName, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Solo puedes modificar tus propios pedidos en borrador.");
        }
        else if (pedido.Estado is EstadoPedido.RecibidoParcial or EstadoPedido.Recibido or EstadoPedido.Cancelado)
        {
            throw new InvalidOperationException($"No se puede modificar un pedido en estado {pedido.Estado}.");
        }
    }
}

// ─── Handlers ───────────────────────────────────────────────────────────────

public class CreatePedidoCommandHandler : IRequestHandler<CreatePedidoCommand, PedidoDetailDto>
{
    private readonly IUnitOfWork _uow;
    private readonly INumeracionService _numeracion;
    private readonly ICurrentUserService _currentUser;

    public CreatePedidoCommandHandler(IUnitOfWork uow, INumeracionService numeracion, ICurrentUserService currentUser)
        => (_uow, _numeracion, _currentUser) = (uow, numeracion, currentUser);

    public async Task<PedidoDetailDto> Handle(CreatePedidoCommand cmd, CancellationToken ct)
    {
        string? direccion = cmd.DireccionEntrega;
        if (cmd.ObraId.HasValue)
        {
            var obra = await _uow.Obras.GetByIdAsync(cmd.ObraId.Value, ct)
                ?? throw new KeyNotFoundException("La obra indicada no existe.");
            if (string.IsNullOrWhiteSpace(direccion))
                direccion = obra.Direccion;
        }

        if (string.IsNullOrWhiteSpace(direccion))
        {
            var empresa = await _uow.ConfiguracionEmpresa.GetAsync(ct);
            direccion = empresa?.ObtenerDireccionEntregaDefecto();
        }

        if (cmd.ProveedorId.HasValue)
        {
            _ = await _uow.Proveedores.GetByIdAsync(cmd.ProveedorId.Value, ct)
                ?? throw new KeyNotFoundException("El proveedor indicado no existe.");
        }

        var numero = await _numeracion.ReservarAsync(TipoNumeracion.Pedido, ct: ct);
        var pedido = Pedido.Create(
            numero,
            cmd.ObraId,
            cmd.ProveedorId,
            cmd.FechaPedido ?? DateTime.UtcNow.Date,
            cmd.FechaEntregaPrevista,
            direccion,
            cmd.ReferenciaProveedor,
            cmd.Observaciones,
            cmd.Origen);

        await _uow.Pedidos.AddAsync(pedido, ct);
        await _uow.SaveChangesAsync(ct);

        var loaded = await _uow.Pedidos.GetByIdWithDetailsAsync(pedido.Id, ct) ?? pedido;
        return PedidoMapper.ToDetailDto(loaded, _currentUser);
    }
}

public class UpdatePedidoCommandHandler : IRequestHandler<UpdatePedidoCommand, PedidoDetailDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public UpdatePedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<PedidoDetailDto?> Handle(UpdatePedidoCommand cmd, CancellationToken ct)
    {
        var pedido = await _uow.Pedidos.GetByIdWithDetailsAsync(cmd.Id, ct);
        if (pedido is null) return null;

        PedidoPermissionGuard.EnsureCanEditPedido(pedido, _currentUser);

        pedido.Update(
            cmd.ObraId,
            cmd.ProveedorId,
            cmd.FechaPedido,
            cmd.FechaEntregaPrevista,
            cmd.DireccionEntrega,
            cmd.ReferenciaProveedor,
            cmd.Observaciones);

        _uow.Pedidos.Update(pedido);
        await _uow.SaveChangesAsync(ct);

        var reloaded = await _uow.Pedidos.GetByIdWithDetailsAsync(pedido.Id, ct) ?? pedido;
        return PedidoMapper.ToDetailDto(reloaded, _currentUser);
    }
}

public class DeletePedidoCommandHandler : IRequestHandler<DeletePedidoCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DeletePedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<bool> Handle(DeletePedidoCommand cmd, CancellationToken ct)
    {
        var pedido = await _uow.Pedidos.GetByIdAsync(cmd.Id, ct);
        if (pedido is null) return false;

        PedidoPermissionGuard.EnsureCanEditPedido(pedido, _currentUser);

        _uow.Pedidos.Delete(pedido);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class CambiarEstadoPedidoCommandHandler : IRequestHandler<CambiarEstadoPedidoCommand, PedidoDetailDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CambiarEstadoPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<PedidoDetailDto?> Handle(CambiarEstadoPedidoCommand cmd, CancellationToken ct)
    {
        if (string.Equals(_currentUser.Role, "Operario", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Solo Admin o Supervisor pueden cambiar el estado de un pedido.");

        var pedido = await _uow.Pedidos.GetByIdWithDetailsAsync(cmd.Id, ct);
        if (pedido is null) return null;

        if (cmd.NuevoEstado == EstadoPedido.Enviado)
        {
            if (!pedido.ProveedorId.HasValue)
                throw new InvalidOperationException("Debes asignar un proveedor antes de enviar el pedido.");
            if (!pedido.Lineas.Any(l => !l.IsDeleted))
                throw new InvalidOperationException("El pedido debe contener al menos una línea antes de enviarlo.");
        }

        pedido.CambiarEstado(cmd.NuevoEstado);
        _uow.Pedidos.Update(pedido);
        await _uow.SaveChangesAsync(ct);
        return PedidoMapper.ToDetailDto(pedido, _currentUser);
    }
}

public class AddLineaPedidoCommandHandler : IRequestHandler<AddLineaPedidoCommand, LineaPedidoDto>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public AddLineaPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<LineaPedidoDto> Handle(AddLineaPedidoCommand cmd, CancellationToken ct)
    {
        var pedido = await _uow.Pedidos.GetByIdWithDetailsAsync(cmd.PedidoId, ct)
            ?? throw new KeyNotFoundException("Pedido no encontrado.");

        PedidoPermissionGuard.EnsureCanEditPedido(pedido, _currentUser);

        var familia = await _uow.FamiliasMaterial.GetByIdAsync(cmd.Linea.FamiliaMaterialId, ct)
            ?? throw new KeyNotFoundException("Familia de material no encontrada.");

        LineaPedidoValidatorHelper.ValidateByTipo(familia.TipoComportamiento, cmd.Linea);

        string? acabadoTexto = cmd.Linea.AcabadoTexto;
        if (cmd.Linea.AcabadoId.HasValue && string.IsNullOrWhiteSpace(acabadoTexto))
        {
            var ac = await _uow.Acabados.GetByIdAsync(cmd.Linea.AcabadoId.Value, ct);
            acabadoTexto = ac?.Nombre;
        }

        string? acabadoInteriorTexto = cmd.Linea.AcabadoInteriorTexto;
        if (cmd.Linea.AcabadoInteriorId.HasValue && string.IsNullOrWhiteSpace(acabadoInteriorTexto))
        {
            var acInt = await _uow.Acabados.GetByIdAsync(cmd.Linea.AcabadoInteriorId.Value, ct);
            acabadoInteriorTexto = acInt?.Nombre;
        }

        var nextOrden = cmd.Linea.Orden ?? (pedido.Lineas.Any(l => !l.IsDeleted) ? pedido.Lineas.Where(l => !l.IsDeleted).Max(l => l.Orden) + 1 : 1);

        var linea = LineaPedido.Create(
            pedido.Id,
            nextOrden,
            familia.Id,
            familia.TipoComportamiento,
            cmd.Linea.Descripcion,
            cmd.Linea.Cantidad,
            string.IsNullOrWhiteSpace(cmd.Linea.Unidad) ? familia.UnidadDefecto : cmd.Linea.Unidad!,
            cmd.Linea.ArticuloCatalogoId,
            cmd.Linea.Referencia,
            string.IsNullOrWhiteSpace(cmd.Linea.Material) ? familia.MaterialDefecto : cmd.Linea.Material,
            familia.PermiteAcabado ? cmd.Linea.AcabadoId : null,
            familia.PermiteAcabado ? acabadoTexto : null,
            familia.PermiteBicolor ? cmd.Linea.AcabadoInteriorId : null,
            familia.PermiteBicolor ? acabadoInteriorTexto : null,
            cmd.Linea.LargoMm,
            cmd.Linea.AnchoMm,
            cmd.Linea.AltoMm,
            cmd.Linea.EspesorMm,
            cmd.Linea.PesoUnitarioKg,
            cmd.Linea.PesoTotalKg,
            cmd.Linea.PrecioUnitario,
            cmd.Linea.UnidadPrecio ?? familia.UnidadPrecioDefecto,
            cmd.Linea.LineaPartidaId,
            cmd.Linea.TieneFormaEspecial,
            cmd.Linea.FormaTipo,
            cmd.Linea.Observaciones);

        await _uow.Pedidos.AddLineaAsync(linea, ct);
        await _uow.SaveChangesAsync(ct);

        var loaded = await _uow.Pedidos.GetLineaByIdAsync(linea.Id, ct) ?? linea;
        return PedidoMapper.ToLineaDto(loaded);
    }
}

public class UpdateLineaPedidoCommandHandler : IRequestHandler<UpdateLineaPedidoCommand, LineaPedidoDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public UpdateLineaPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<LineaPedidoDto?> Handle(UpdateLineaPedidoCommand cmd, CancellationToken ct)
    {
        var linea = await _uow.Pedidos.GetLineaByIdAsync(cmd.LineaId, ct);
        if (linea is null || linea.PedidoId != cmd.PedidoId) return null;

        PedidoPermissionGuard.EnsureCanEditPedido(linea.Pedido, _currentUser);

        var familia = await _uow.FamiliasMaterial.GetByIdAsync(cmd.Linea.FamiliaMaterialId, ct)
            ?? throw new KeyNotFoundException("Familia de material no encontrada.");

        LineaPedidoValidatorHelper.ValidateByTipo(familia.TipoComportamiento, cmd.Linea);

        string? acabadoTexto = cmd.Linea.AcabadoTexto;
        if (cmd.Linea.AcabadoId.HasValue && string.IsNullOrWhiteSpace(acabadoTexto))
        {
            var ac = await _uow.Acabados.GetByIdAsync(cmd.Linea.AcabadoId.Value, ct);
            acabadoTexto = ac?.Nombre;
        }

        string? acabadoInteriorTexto = cmd.Linea.AcabadoInteriorTexto;
        if (cmd.Linea.AcabadoInteriorId.HasValue && string.IsNullOrWhiteSpace(acabadoInteriorTexto))
        {
            var acInt = await _uow.Acabados.GetByIdAsync(cmd.Linea.AcabadoInteriorId.Value, ct);
            acabadoInteriorTexto = acInt?.Nombre;
        }

        linea.Update(
            cmd.Linea.Orden ?? linea.Orden,
            familia.Id,
            familia.TipoComportamiento,
            cmd.Linea.Descripcion,
            cmd.Linea.Cantidad,
            string.IsNullOrWhiteSpace(cmd.Linea.Unidad) ? familia.UnidadDefecto : cmd.Linea.Unidad!,
            cmd.Linea.ArticuloCatalogoId,
            cmd.Linea.Referencia,
            string.IsNullOrWhiteSpace(cmd.Linea.Material) ? familia.MaterialDefecto : cmd.Linea.Material,
            familia.PermiteAcabado ? cmd.Linea.AcabadoId : null,
            familia.PermiteAcabado ? acabadoTexto : null,
            familia.PermiteBicolor ? cmd.Linea.AcabadoInteriorId : null,
            familia.PermiteBicolor ? acabadoInteriorTexto : null,
            cmd.Linea.LargoMm,
            cmd.Linea.AnchoMm,
            cmd.Linea.AltoMm,
            cmd.Linea.EspesorMm,
            cmd.Linea.PesoUnitarioKg,
            cmd.Linea.PesoTotalKg,
            cmd.Linea.PrecioUnitario,
            cmd.Linea.UnidadPrecio ?? familia.UnidadPrecioDefecto,
            cmd.Linea.LineaPartidaId,
            cmd.Linea.TieneFormaEspecial,
            cmd.Linea.FormaTipo,
            cmd.Linea.Observaciones);

        await _uow.SaveChangesAsync(ct);

        var reloaded = await _uow.Pedidos.GetLineaByIdAsync(linea.Id, ct) ?? linea;
        return PedidoMapper.ToLineaDto(reloaded);
    }
}

public class DeleteLineaPedidoCommandHandler : IRequestHandler<DeleteLineaPedidoCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DeleteLineaPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<bool> Handle(DeleteLineaPedidoCommand cmd, CancellationToken ct)
    {
        var linea = await _uow.Pedidos.GetLineaByIdAsync(cmd.LineaId, ct);
        if (linea is null || linea.PedidoId != cmd.PedidoId) return false;

        PedidoPermissionGuard.EnsureCanEditPedido(linea.Pedido, _currentUser);

        _uow.Pedidos.DeleteLinea(linea);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class DuplicarLineaPedidoCommandHandler : IRequestHandler<DuplicarLineaPedidoCommand, LineaPedidoDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DuplicarLineaPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<LineaPedidoDto?> Handle(DuplicarLineaPedidoCommand cmd, CancellationToken ct)
    {
        var origen = await _uow.Pedidos.GetLineaByIdAsync(cmd.LineaId, ct);
        if (origen is null || origen.PedidoId != cmd.PedidoId) return null;

        PedidoPermissionGuard.EnsureCanEditPedido(origen.Pedido, _currentUser);

        var pedido = await _uow.Pedidos.GetByIdWithDetailsAsync(cmd.PedidoId, ct)!;
        var nextOrden = pedido!.Lineas.Any(l => !l.IsDeleted) ? pedido.Lineas.Where(l => !l.IsDeleted).Max(l => l.Orden) + 1 : 1;

        var copia = LineaPedido.Create(
            origen.PedidoId,
            nextOrden,
            origen.FamiliaMaterialId,
            origen.Tipo,
            origen.Descripcion,
            origen.Cantidad,
            origen.Unidad,
            origen.ArticuloCatalogoId,
            origen.Referencia,
            origen.Material,
            origen.AcabadoId,
            origen.AcabadoTexto,
            origen.AcabadoInteriorId,
            origen.AcabadoInteriorTexto,
            origen.LargoMm,
            origen.AnchoMm,
            origen.AltoMm,
            origen.EspesorMm,
            origen.PesoUnitarioKg,
            origen.PesoTotalKg,
            origen.PrecioUnitario,
            origen.UnidadPrecio,
            origen.LineaPartidaId,
            origen.TieneFormaEspecial,
            origen.FormaTipo,
            origen.Observaciones);

        await _uow.Pedidos.AddLineaAsync(copia, ct);
        await _uow.SaveChangesAsync(ct);

        var loaded = await _uow.Pedidos.GetLineaByIdAsync(copia.Id, ct) ?? copia;
        return PedidoMapper.ToLineaDto(loaded);
    }
}

public class AddAdjuntoLineaPedidoCommandHandler : IRequestHandler<AddAdjuntoLineaPedidoCommand, UploadAdjuntoResultDto>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _storage;
    private readonly IDxfParserService _dxfParser;

    public AddAdjuntoLineaPedidoCommandHandler(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        IFileStorageService storage,
        IDxfParserService dxfParser)
        => (_uow, _currentUser, _storage, _dxfParser) = (uow, currentUser, storage, dxfParser);

    public async Task<UploadAdjuntoResultDto> Handle(AddAdjuntoLineaPedidoCommand cmd, CancellationToken ct)
    {
        var linea = await _uow.Pedidos.GetLineaByIdAsync(cmd.LineaId, ct)
            ?? throw new KeyNotFoundException("Línea de pedido no encontrada.");

        if (linea.PedidoId != cmd.PedidoId)
            throw new KeyNotFoundException("La línea no pertenece al pedido indicado.");

        PedidoPermissionGuard.EnsureCanEditPedido(linea.Pedido, _currentUser);

        var ext = Path.GetExtension(cmd.FileName).ToLowerInvariant();
        var allowed = new[] { ".dxf", ".jpg", ".jpeg", ".png", ".webp", ".pdf", ".svg" };
        if (!allowed.Contains(ext))
            throw new InvalidOperationException("Formato de archivo no soportado. Usa DXF, JPG, PNG, WEBP, PDF o SVG.");

        // Copiamos a MemoryStream para poder leer DXF y guardar en disco sin agotar el stream
        using var ms = new MemoryStream();
        await cmd.FileStream.CopyToAsync(ms, ct);
        ms.Position = 0;

        string? svgLimpio = null;
        string? geometriaJson = null;
        decimal? dxfAncho = null;
        decimal? dxfAlto = null;
        bool medidasActualizadas = false;

        if (ext == ".dxf")
        {
            var parseResult = await _dxfParser.ParseAsync(ms, ct);
            if (parseResult.Exito)
            {
                svgLimpio = parseResult.SvgLimpio;
                geometriaJson = parseResult.GeometriaJson;
                dxfAncho = parseResult.AnchoMm;
                dxfAlto = parseResult.AltoMm;

                if (cmd.AplicarMedidasDxf && dxfAncho > 0 && dxfAlto > 0 && (!linea.AnchoMm.HasValue || !linea.AltoMm.HasValue))
                {
                    linea.ActualizarMedidasEnvolventes(dxfAncho, dxfAlto);
                    medidasActualizadas = true;
                }
            }
            ms.Position = 0;
        }

        var url = await _storage.SaveFileAsync(ms, cmd.FileName, "pedidos", ct);

        var adjunto = AdjuntoLineaPedido.Create(
            linea.Id,
            TipoOrigenAdjunto.ArchivoDefinido,
            cmd.FileName,
            cmd.MimeType,
            url,
            geometriaJson,
            svgLimpio,
            cmd.ReferenciaCara,
            cmd.Observaciones);

        linea.MarcarFormaEspecial(true, ext == ".dxf" ? "DXF" : (linea.FormaTipo ?? "Plano"));

        await _uow.Pedidos.AddAdjuntoAsync(adjunto, ct);
        await _uow.SaveChangesAsync(ct);

        return new UploadAdjuntoResultDto(
            PedidoMapper.ToAdjuntoDto(adjunto),
            dxfAncho,
            dxfAlto,
            medidasActualizadas);
    }
}

public class DeleteAdjuntoLineaPedidoCommandHandler : IRequestHandler<DeleteAdjuntoLineaPedidoCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _storage;

    public DeleteAdjuntoLineaPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser, IFileStorageService storage)
        => (_uow, _currentUser, _storage) = (uow, currentUser, storage);

    public async Task<bool> Handle(DeleteAdjuntoLineaPedidoCommand cmd, CancellationToken ct)
    {
        var adjunto = await _uow.Pedidos.GetAdjuntoByIdAsync(cmd.AdjuntoId, ct);
        if (adjunto is null || adjunto.LineaPedidoId != cmd.LineaId || adjunto.LineaPedido.PedidoId != cmd.PedidoId)
            return false;

        PedidoPermissionGuard.EnsureCanEditPedido(adjunto.LineaPedido.Pedido, _currentUser);

        if (!string.IsNullOrWhiteSpace(adjunto.ArchivoOriginalUrl))
            await _storage.DeleteFileAsync(adjunto.ArchivoOriginalUrl, ct);

        _uow.Pedidos.DeleteAdjunto(adjunto);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

// ─── Validación de negocio por TipoLineaPedido ──────────────────────────────

internal static class LineaPedidoValidatorHelper
{
    public static void ValidateByTipo(TipoLineaPedido tipo, SaveLineaPedidoRequest req)
    {
        var errors = new List<FluentValidation.Results.ValidationFailure>();

        if (string.IsNullOrWhiteSpace(req.Descripcion))
            errors.Add(new("descripcion", "La descripción de la línea es obligatoria."));
        if (req.Cantidad <= 0)
            errors.Add(new("cantidad", "La cantidad debe ser mayor que 0."));

        switch (tipo)
        {
            case TipoLineaPedido.Barra:
                if (!req.LargoMm.HasValue || req.LargoMm <= 0)
                    errors.Add(new("largoMm", "Para barras/perfiles el largo en mm es obligatorio y debe ser mayor que 0."));
                break;

            case TipoLineaPedido.Vidrio:
                if (!req.AnchoMm.HasValue || req.AnchoMm <= 0 || !req.AltoMm.HasValue || req.AltoMm <= 0)
                    errors.Add(new("medidas", "Para vidrios el ancho y alto en mm son obligatorios y deben ser mayores que 0."));
                break;

            case TipoLineaPedido.Chapa:
                if (!req.AnchoMm.HasValue || req.AnchoMm <= 0 || !req.AltoMm.HasValue || req.AltoMm <= 0)
                    errors.Add(new("medidas", "Para chapas el ancho y alto en mm son obligatorios y deben ser mayores que 0."));
                if (!req.EspesorMm.HasValue || req.EspesorMm <= 0)
                    errors.Add(new("espesorMm", "Para chapas el espesor en mm es obligatorio y debe ser mayor que 0."));
                break;
        }

        if (errors.Count > 0)
            throw new FluentValidation.ValidationException(errors);
    }
}
