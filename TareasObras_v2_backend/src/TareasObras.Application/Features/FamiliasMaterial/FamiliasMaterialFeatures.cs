using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Domain.Entities;
using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.FamiliasMaterial;

public record FamiliaMaterialDto(
    Guid Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    Guid? FamiliaPadreId,
    string? FamiliaPadreNombre,
    TipoLineaPedido TipoComportamiento,
    string TipoComportamientoNombre,
    string? MaterialDefecto,
    string UnidadDefecto,
    UnidadPrecioPedido UnidadPrecioDefecto,
    bool PermiteAcabado,
    bool PermiteBicolor,
    bool EsOptimizableCorte,
    bool Activa,
    int Orden);

public record GetFamiliasMaterialQuery(bool SoloActivas = false) : IRequest<IEnumerable<FamiliaMaterialDto>>;

public record CreateFamiliaMaterialCommand(
    string Codigo,
    string Nombre,
    TipoLineaPedido TipoComportamiento,
    string? Descripcion,
    Guid? FamiliaPadreId,
    string? MaterialDefecto,
    string UnidadDefecto,
    UnidadPrecioPedido UnidadPrecioDefecto,
    bool PermiteAcabado,
    bool PermiteBicolor,
    bool EsOptimizableCorte,
    int Orden) : IRequest<FamiliaMaterialDto>;

public record UpdateFamiliaMaterialCommand(
    Guid Id,
    string Codigo,
    string Nombre,
    TipoLineaPedido TipoComportamiento,
    string? Descripcion,
    Guid? FamiliaPadreId,
    string? MaterialDefecto,
    string UnidadDefecto,
    UnidadPrecioPedido UnidadPrecioDefecto,
    bool PermiteAcabado,
    bool PermiteBicolor,
    bool EsOptimizableCorte,
    bool Activa,
    int Orden) : IRequest<FamiliaMaterialDto?>;

public record DeleteFamiliaMaterialCommand(Guid Id) : IRequest<bool>;

internal static class FamiliaMaterialMapper
{
    public static FamiliaMaterialDto ToDto(FamiliaMaterial f) => new(
        f.Id,
        f.Codigo,
        f.Nombre,
        f.Descripcion,
        f.FamiliaPadreId,
        f.FamiliaPadre?.Nombre,
        f.TipoComportamiento,
        f.TipoComportamiento.ToString(),
        f.MaterialDefecto,
        f.UnidadDefecto,
        f.UnidadPrecioDefecto,
        f.PermiteAcabado,
        f.PermiteBicolor,
        f.EsOptimizableCorte,
        f.Activa,
        f.Orden);
}

public class GetFamiliasMaterialQueryHandler : IRequestHandler<GetFamiliasMaterialQuery, IEnumerable<FamiliaMaterialDto>>
{
    private readonly IUnitOfWork _uow;
    public GetFamiliasMaterialQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<FamiliaMaterialDto>> Handle(GetFamiliasMaterialQuery req, CancellationToken ct)
    {
        var list = await _uow.FamiliasMaterial.GetAllAsync(req.SoloActivas, ct);
        return list.Select(FamiliaMaterialMapper.ToDto);
    }
}

public class CreateFamiliaMaterialCommandHandler : IRequestHandler<CreateFamiliaMaterialCommand, FamiliaMaterialDto>
{
    private readonly IUnitOfWork _uow;
    public CreateFamiliaMaterialCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<FamiliaMaterialDto> Handle(CreateFamiliaMaterialCommand cmd, CancellationToken ct)
    {
        var existente = await _uow.FamiliasMaterial.GetByCodigoAsync(cmd.Codigo, ct);
        if (existente is not null)
            throw new InvalidOperationException($"Ya existe una familia con el código '{cmd.Codigo}'.");

        var entity = FamiliaMaterial.Create(
            cmd.Codigo, cmd.Nombre, cmd.TipoComportamiento, cmd.Descripcion,
            cmd.FamiliaPadreId, cmd.MaterialDefecto, cmd.UnidadDefecto, cmd.UnidadPrecioDefecto,
            cmd.PermiteAcabado, cmd.PermiteBicolor, cmd.EsOptimizableCorte, cmd.Orden);

        await _uow.FamiliasMaterial.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);

        var saved = await _uow.FamiliasMaterial.GetByIdAsync(entity.Id, ct) ?? entity;
        return FamiliaMaterialMapper.ToDto(saved);
    }
}

public class UpdateFamiliaMaterialCommandHandler : IRequestHandler<UpdateFamiliaMaterialCommand, FamiliaMaterialDto?>
{
    private readonly IUnitOfWork _uow;
    public UpdateFamiliaMaterialCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<FamiliaMaterialDto?> Handle(UpdateFamiliaMaterialCommand cmd, CancellationToken ct)
    {
        var entity = await _uow.FamiliasMaterial.GetByIdAsync(cmd.Id, ct);
        if (entity is null) return null;

        if (cmd.FamiliaPadreId.HasValue && cmd.FamiliaPadreId.Value == cmd.Id)
            throw new InvalidOperationException("Una familia no puede ser padre de sí misma.");

        var dup = await _uow.FamiliasMaterial.GetByCodigoAsync(cmd.Codigo, ct);
        if (dup is not null && dup.Id != entity.Id)
            throw new InvalidOperationException($"Ya existe otra familia con el código '{cmd.Codigo}'.");

        entity.Update(
            cmd.Codigo, cmd.Nombre, cmd.TipoComportamiento, cmd.Descripcion,
            cmd.FamiliaPadreId, cmd.MaterialDefecto, cmd.UnidadDefecto, cmd.UnidadPrecioDefecto,
            cmd.PermiteAcabado, cmd.PermiteBicolor, cmd.EsOptimizableCorte, cmd.Activa, cmd.Orden);

        _uow.FamiliasMaterial.Update(entity);
        await _uow.SaveChangesAsync(ct);
        return FamiliaMaterialMapper.ToDto(entity);
    }
}

public class DeleteFamiliaMaterialCommandHandler : IRequestHandler<DeleteFamiliaMaterialCommand, bool>
{
    private readonly IUnitOfWork _uow;
    public DeleteFamiliaMaterialCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(DeleteFamiliaMaterialCommand cmd, CancellationToken ct)
    {
        var entity = await _uow.FamiliasMaterial.GetByIdAsync(cmd.Id, ct);
        if (entity is null) return false;
        _uow.FamiliasMaterial.Delete(entity);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
