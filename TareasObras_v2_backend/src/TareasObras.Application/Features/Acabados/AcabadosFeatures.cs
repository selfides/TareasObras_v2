using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Domain.Entities;
using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.Acabados;

public record AcabadoDto(
    Guid Id,
    string Codigo,
    string Nombre,
    GrupoAcabado Grupo,
    string GrupoNombre,
    string? ColorHex,
    decimal? IncrementoPorcentaje,
    bool Activo);

public record GetAcabadosQuery(bool SoloActivos = false) : IRequest<IEnumerable<AcabadoDto>>;

public record CreateAcabadoCommand(
    string Codigo,
    string Nombre,
    GrupoAcabado Grupo,
    string? ColorHex,
    decimal? IncrementoPorcentaje) : IRequest<AcabadoDto>;

public record UpdateAcabadoCommand(
    Guid Id,
    string Codigo,
    string Nombre,
    GrupoAcabado Grupo,
    string? ColorHex,
    decimal? IncrementoPorcentaje,
    bool Activo) : IRequest<AcabadoDto?>;

public record DeleteAcabadoCommand(Guid Id) : IRequest<bool>;

internal static class AcabadoMapper
{
    public static AcabadoDto ToDto(Acabado a) => new(
        a.Id, a.Codigo, a.Nombre, a.Grupo, a.Grupo.ToString(),
        a.ColorHex, a.IncrementoPorcentaje, a.Activo);
}

public class GetAcabadosQueryHandler : IRequestHandler<GetAcabadosQuery, IEnumerable<AcabadoDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAcabadosQueryHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<AcabadoDto>> Handle(GetAcabadosQuery req, CancellationToken ct)
    {
        var list = await _uow.Acabados.GetAllAsync(req.SoloActivos, ct);
        return list.Select(AcabadoMapper.ToDto);
    }
}

public class CreateAcabadoCommandHandler : IRequestHandler<CreateAcabadoCommand, AcabadoDto>
{
    private readonly IUnitOfWork _uow;
    public CreateAcabadoCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AcabadoDto> Handle(CreateAcabadoCommand cmd, CancellationToken ct)
    {
        var existente = await _uow.Acabados.GetByCodigoAsync(cmd.Codigo, ct);
        if (existente is not null)
            throw new InvalidOperationException($"Ya existe un acabado con el código '{cmd.Codigo}'.");

        var entity = Acabado.Create(cmd.Codigo, cmd.Nombre, cmd.Grupo, cmd.ColorHex, cmd.IncrementoPorcentaje);
        await _uow.Acabados.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        return AcabadoMapper.ToDto(entity);
    }
}

public class UpdateAcabadoCommandHandler : IRequestHandler<UpdateAcabadoCommand, AcabadoDto?>
{
    private readonly IUnitOfWork _uow;
    public UpdateAcabadoCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AcabadoDto?> Handle(UpdateAcabadoCommand cmd, CancellationToken ct)
    {
        var entity = await _uow.Acabados.GetByIdAsync(cmd.Id, ct);
        if (entity is null) return null;

        var dup = await _uow.Acabados.GetByCodigoAsync(cmd.Codigo, ct);
        if (dup is not null && dup.Id != entity.Id)
            throw new InvalidOperationException($"Ya existe otro acabado con el código '{cmd.Codigo}'.");

        entity.Update(cmd.Codigo, cmd.Nombre, cmd.Grupo, cmd.ColorHex, cmd.IncrementoPorcentaje, cmd.Activo);
        _uow.Acabados.Update(entity);
        await _uow.SaveChangesAsync(ct);
        return AcabadoMapper.ToDto(entity);
    }
}

public class DeleteAcabadoCommandHandler : IRequestHandler<DeleteAcabadoCommand, bool>
{
    private readonly IUnitOfWork _uow;
    public DeleteAcabadoCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(DeleteAcabadoCommand cmd, CancellationToken ct)
    {
        var entity = await _uow.Acabados.GetByIdAsync(cmd.Id, ct);
        if (entity is null) return false;
        _uow.Acabados.Delete(entity);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
