using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TareasObras.Application.Features.Acabados;

namespace TareasObras.API.Controllers;

[Authorize]
[ApiController]
[Route("api/acabados")]
public class AcabadosController : ControllerBase
{
    private readonly IMediator _mediator;
    public AcabadosController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool soloActivos = false, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetAcabadosQuery(soloActivos), ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> Create([FromBody] CreateAcabadoCommand command, CancellationToken ct = default)
        => Ok(await _mediator.Send(command, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAcabadoCommand command, CancellationToken ct = default)
    {
        if (id != command.Id) return BadRequest("El ID de la ruta no coincide con el cuerpo.");
        var res = await _mediator.Send(command, ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
        => await _mediator.Send(new DeleteAcabadoCommand(id), ct) ? NoContent() : NotFound();
}
