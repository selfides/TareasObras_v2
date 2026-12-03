using System.Text.Json;
using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Application.Features.Pedidos.DTOs;
using TareasObras.Application.Features.Pedidos.Queries;
using TareasObras.Domain.Entities;
using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.Pedidos.Commands;

public record AnalizarCroquisIaCommand(
    Guid PedidoId,
    Guid LineaId,
    Stream ImageStream,
    string FileName,
    string MimeType,
    string? ReferenciaCara,
    string? Observaciones,
    bool AplicarMedidas = true) : IRequest<AnalizarCroquisIaResultDto>;

public record UpdateGeometriaAdjuntoCommand(
    Guid PedidoId,
    Guid LineaId,
    Guid AdjuntoId,
    GeometriaCroquisDto Geometria,
    string? ReferenciaCara,
    string? Observaciones,
    bool AplicarMedidas = true) : IRequest<AdjuntoLineaPedidoDto?>;

public class AnalizarCroquisIaCommandHandler : IRequestHandler<AnalizarCroquisIaCommand, AnalizarCroquisIaResultDto>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _storage;
    private readonly ICroquisIaService _croquisIa;

    private static readonly JsonSerializerOptions CamelOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AnalizarCroquisIaCommandHandler(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        IFileStorageService storage,
        ICroquisIaService croquisIa)
        => (_uow, _currentUser, _storage, _croquisIa) = (uow, currentUser, storage, croquisIa);

    public async Task<AnalizarCroquisIaResultDto> Handle(AnalizarCroquisIaCommand cmd, CancellationToken ct)
    {
        var linea = await _uow.Pedidos.GetLineaByIdAsync(cmd.LineaId, ct)
            ?? throw new KeyNotFoundException("Línea de pedido no encontrada.");

        if (linea.PedidoId != cmd.PedidoId)
            throw new KeyNotFoundException("La línea no pertenece al pedido indicado.");

        PedidoPermissionGuard.EnsureCanEditPedido(linea.Pedido, _currentUser);

        var ext = Path.GetExtension(cmd.FileName).ToLowerInvariant();
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowed.Contains(ext))
            throw new InvalidOperationException("Para limpiar un croquis a mano alzada con IA sube una imagen JPG, PNG o WEBP.");

        using var ms = new MemoryStream();
        await cmd.ImageStream.CopyToAsync(ms, ct);
        ms.Position = 0;

        var (geometria, usadoRespaldo) = await _croquisIa.AnalizarCroquisAsync(
            ms,
            cmd.MimeType,
            linea.AnchoMm,
            linea.AltoMm,
            ct);

        ms.Position = 0;
        var originalUrl = await _storage.SaveFileAsync(ms, cmd.FileName, "pedidos", ct);

        var svgLimpio = _croquisIa.GenerarSvgLimpio(geometria, cmd.ReferenciaCara);
        var geometriaJson = JsonSerializer.Serialize(geometria, CamelOpts);

        bool medidasActualizadas = false;
        if (cmd.AplicarMedidas && geometria.AnchoMm > 0 && geometria.AltoMm > 0)
        {
            linea.ActualizarMedidasEnvolventes(geometria.AnchoMm, geometria.AltoMm);
            medidasActualizadas = true;
        }

        linea.MarcarFormaEspecial(true, geometria.TipoForma);

        var obsFinal = string.IsNullOrWhiteSpace(cmd.Observaciones)
            ? geometria.NotasDetectadas
            : cmd.Observaciones;

        var adjunto = AdjuntoLineaPedido.Create(
            linea.Id,
            TipoOrigenAdjunto.ManoAlzadaIA,
            cmd.FileName,
            cmd.MimeType,
            originalUrl,
            geometriaJson,
            svgLimpio,
            cmd.ReferenciaCara,
            obsFinal);

        await _uow.Pedidos.AddAdjuntoAsync(adjunto, ct);
        await _uow.SaveChangesAsync(ct);

        return new AnalizarCroquisIaResultDto(
            PedidoMapper.ToAdjuntoDto(adjunto),
            geometria,
            medidasActualizadas,
            usadoRespaldo);
    }
}

public class UpdateGeometriaAdjuntoCommandHandler : IRequestHandler<UpdateGeometriaAdjuntoCommand, AdjuntoLineaPedidoDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ICroquisIaService _croquisIa;

    private static readonly JsonSerializerOptions CamelOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public UpdateGeometriaAdjuntoCommandHandler(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        ICroquisIaService croquisIa)
        => (_uow, _currentUser, _croquisIa) = (uow, currentUser, croquisIa);

    public async Task<AdjuntoLineaPedidoDto?> Handle(UpdateGeometriaAdjuntoCommand cmd, CancellationToken ct)
    {
        var adjunto = await _uow.Pedidos.GetAdjuntoByIdAsync(cmd.AdjuntoId, ct);
        if (adjunto is null || adjunto.LineaPedidoId != cmd.LineaId || adjunto.LineaPedido.PedidoId != cmd.PedidoId)
            return null;

        PedidoPermissionGuard.EnsureCanEditPedido(adjunto.LineaPedido.Pedido, _currentUser);

        var svgLimpio = _croquisIa.GenerarSvgLimpio(cmd.Geometria, cmd.ReferenciaCara);
        var geometriaJson = JsonSerializer.Serialize(cmd.Geometria, CamelOpts);

        adjunto.Update(cmd.ReferenciaCara, cmd.Observaciones, geometriaJson, svgLimpio);

        if (cmd.AplicarMedidas && cmd.Geometria.AnchoMm > 0 && cmd.Geometria.AltoMm > 0)
        {
            adjunto.LineaPedido.ActualizarMedidasEnvolventes(cmd.Geometria.AnchoMm, cmd.Geometria.AltoMm);
            adjunto.LineaPedido.MarcarFormaEspecial(true, cmd.Geometria.TipoForma);
        }

        await _uow.SaveChangesAsync(ct);
        return PedidoMapper.ToAdjuntoDto(adjunto);
    }
}
