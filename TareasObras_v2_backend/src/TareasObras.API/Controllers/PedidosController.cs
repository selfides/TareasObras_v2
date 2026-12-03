using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Application.Features.Pedidos.Commands;
using TareasObras.Application.Features.Pedidos.DTOs;
using TareasObras.Application.Features.Pedidos.Queries;
using TareasObras.Domain.Enums;

namespace TareasObras.API.Controllers;

[Authorize]
[ApiController]
[Route("api/pedidos")]
public class PedidosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;
    private readonly ICroquisIaService _croquisIa;

    public PedidosController(
        IMediator mediator,
        IUnitOfWork uow,
        IFileStorageService storage,
        ICroquisIaService croquisIa)
        => (_mediator, _uow, _storage, _croquisIa) = (mediator, uow, storage, croquisIa);

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? obraId = null,
        [FromQuery] bool soloStock = false,
        [FromQuery] Guid? proveedorId = null,
        [FromQuery] EstadoPedido? estado = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetPedidosQuery(obraId, soloStock, proveedorId, estado, search), ct));

    [HttpGet("obra/{obraId:guid}")]
    public async Task<IActionResult> GetByObra(Guid obraId, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetPedidosByObraQuery(obraId), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct = default)
    {
        var pedido = await _mediator.Send(new GetPedidoByIdQuery(id), ct);
        return pedido is null ? NotFound() : Ok(pedido);
    }

    // Admin, Supervisor y Operario (Operario crea siempre en Borrador)
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePedidoCommand command, CancellationToken ct = default)
    {
        var res = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = res.Id }, res);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePedidoCommand command, CancellationToken ct = default)
    {
        if (id != command.Id) return BadRequest("El ID de la ruta no coincide con el cuerpo.");
        var res = await _mediator.Send(command, ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
        => await _mediator.Send(new DeletePedidoCommand(id), ct) ? NoContent() : NotFound();

    public record CambiarEstadoRequest(EstadoPedido NuevoEstado);

    [HttpPatch("{id:guid}/estado")]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> CambiarEstado(Guid id, [FromBody] CambiarEstadoRequest req, CancellationToken ct = default)
    {
        var res = await _mediator.Send(new CambiarEstadoPedidoCommand(id, req.NuevoEstado), ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpPost("{id:guid}/lineas")]
    public async Task<IActionResult> AddLinea(Guid id, [FromBody] SaveLineaPedidoRequest req, CancellationToken ct = default)
        => Ok(await _mediator.Send(new AddLineaPedidoCommand(id, req), ct));

    [HttpPut("{id:guid}/lineas/{lineaId:guid}")]
    public async Task<IActionResult> UpdateLinea(Guid id, Guid lineaId, [FromBody] SaveLineaPedidoRequest req, CancellationToken ct = default)
    {
        var res = await _mediator.Send(new UpdateLineaPedidoCommand(id, lineaId, req), ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpDelete("{id:guid}/lineas/{lineaId:guid}")]
    public async Task<IActionResult> DeleteLinea(Guid id, Guid lineaId, CancellationToken ct = default)
        => await _mediator.Send(new DeleteLineaPedidoCommand(id, lineaId), ct) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/lineas/{lineaId:guid}/duplicar")]
    public async Task<IActionResult> DuplicarLinea(Guid id, Guid lineaId, CancellationToken ct = default)
    {
        var res = await _mediator.Send(new DuplicarLineaPedidoCommand(id, lineaId), ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpPost("{id:guid}/lineas/{lineaId:guid}/adjuntos")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> UploadAdjunto(
        Guid id,
        Guid lineaId,
        IFormFile file,
        [FromForm] string? referenciaCara = null,
        [FromForm] string? observaciones = null,
        [FromForm] bool aplicarMedidasDxf = true,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Debes adjuntar un archivo válido.");

        await using var stream = file.OpenReadStream();
        var res = await _mediator.Send(new AddAdjuntoLineaPedidoCommand(
            id,
            lineaId,
            stream,
            file.FileName,
            file.ContentType ?? "application/octet-stream",
            referenciaCara,
            observaciones,
            aplicarMedidasDxf), ct);

        return Ok(res);
    }

    [HttpGet("{id:guid}/lineas/{lineaId:guid}/adjuntos/{adjuntoId:guid}/archivo")]
    public async Task<IActionResult> DownloadAdjunto(Guid id, Guid lineaId, Guid adjuntoId, CancellationToken ct = default)
    {
        var adjunto = await _uow.Pedidos.GetAdjuntoByIdAsync(adjuntoId, ct);
        if (adjunto is null || adjunto.LineaPedidoId != lineaId || adjunto.LineaPedido.PedidoId != id)
            return NotFound();

        if (string.IsNullOrWhiteSpace(adjunto.ArchivoOriginalUrl))
            return NotFound();

        var stream = await _storage.GetFileAsync(adjunto.ArchivoOriginalUrl, ct);
        if (stream is null) return NotFound();

        return File(stream, adjunto.MimeType, adjunto.NombreArchivoOriginal);
    }

    [HttpDelete("{id:guid}/lineas/{lineaId:guid}/adjuntos/{adjuntoId:guid}")]
    public async Task<IActionResult> DeleteAdjunto(Guid id, Guid lineaId, Guid adjuntoId, CancellationToken ct = default)
        => await _mediator.Send(new DeleteAdjuntoLineaPedidoCommand(id, lineaId, adjuntoId), ct) ? NoContent() : NotFound();

    // ─── Fase 2: Recepción, IA Croquis Mano Alzada y Exportación DXF ──────

    [HttpPost("{id:guid}/recepcion")]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> RegistrarRecepcion(
        Guid id,
        [FromBody] RegistrarRecepcionRequest request,
        CancellationToken ct = default)
        => Ok(await _mediator.Send(new RegistrarRecepcionPedidoCommand(id, request), ct));

    [HttpPost("{id:guid}/lineas/{lineaId:guid}/adjuntos/analizar-croquis-ia")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> AnalizarCroquisIa(
        Guid id,
        Guid lineaId,
        IFormFile file,
        [FromForm] string? referenciaCara = null,
        [FromForm] string? observaciones = null,
        [FromForm] bool aplicarMedidas = true,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Debes subir una imagen válida del croquis.");

        await using var stream = file.OpenReadStream();
        var res = await _mediator.Send(new AnalizarCroquisIaCommand(
            id,
            lineaId,
            stream,
            file.FileName,
            file.ContentType ?? "image/jpeg",
            referenciaCara,
            observaciones,
            aplicarMedidas), ct);

        return Ok(res);
    }

    public record UpdateGeometriaRequest(
        GeometriaCroquisDto Geometria,
        string? ReferenciaCara,
        string? Observaciones,
        bool AplicarMedidas = true);

    [HttpPut("{id:guid}/lineas/{lineaId:guid}/adjuntos/{adjuntoId:guid}/geometria")]
    public async Task<IActionResult> UpdateGeometriaAdjunto(
        Guid id,
        Guid lineaId,
        Guid adjuntoId,
        [FromBody] UpdateGeometriaRequest req,
        CancellationToken ct = default)
    {
        var res = await _mediator.Send(new UpdateGeometriaAdjuntoCommand(
            id, lineaId, adjuntoId, req.Geometria, req.ReferenciaCara, req.Observaciones, req.AplicarMedidas), ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpGet("{id:guid}/lineas/{lineaId:guid}/adjuntos/{adjuntoId:guid}/exportar-dxf")]
    public async Task<IActionResult> ExportarDxf(Guid id, Guid lineaId, Guid adjuntoId, CancellationToken ct = default)
    {
        var adjunto = await _uow.Pedidos.GetAdjuntoByIdAsync(adjuntoId, ct);
        if (adjunto is null || adjunto.LineaPedidoId != lineaId || adjunto.LineaPedido.PedidoId != id)
            return NotFound();

        var baseName = Path.GetFileNameWithoutExtension(adjunto.NombreArchivoOriginal);
        var dxfName = $"{baseName}_limpio.dxf";

        if (!string.IsNullOrWhiteSpace(adjunto.GeometriaJson))
        {
            var geom = JsonSerializer.Deserialize<GeometriaCroquisDto>(
                adjunto.GeometriaJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (geom?.Vertices is { Count: >= 2 })
            {
                var dxfContent = _croquisIa.ExportarDxf(geom);
                var bytes = Encoding.UTF8.GetBytes(dxfContent);
                return File(bytes, "application/dxf", dxfName);
            }
        }

        // Si no tiene vértices editables pero el archivo original es .dxf, lo devolvemos tal cual
        if (!string.IsNullOrWhiteSpace(adjunto.ArchivoOriginalUrl) &&
            adjunto.NombreArchivoOriginal.EndsWith(".dxf", StringComparison.OrdinalIgnoreCase))
        {
            var stream = await _storage.GetFileAsync(adjunto.ArchivoOriginalUrl, ct);
            if (stream is not null)
                return File(stream, "application/dxf", adjunto.NombreArchivoOriginal);
        }

        return BadRequest("Este adjunto no dispone de geometría vectorial exportable a DXF.");
    }
}
