using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TareasObras.Application.Features.FamiliasMaterial;

namespace TareasObras.API.Controllers;

[Authorize]
[ApiController]
[Route("api/familias-material")]
public class FamiliasMaterialController : ControllerBase
{
    private readonly IMediator _mediator;
    public FamiliasMaterialController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool soloActivas = false, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetFamiliasMaterialQuery(soloActivas), ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> Create([FromBody] CreateFamiliaMaterialCommand command, CancellationToken ct = default)
        => Ok(await _mediator.Send(command, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFamiliaMaterialCommand command, CancellationToken ct = default)
    {
        if (id != command.Id) return BadRequest("El ID de la ruta no coincide con el cuerpo.");
        var res = await _mediator.Send(command, ct);
        return res is null ? NotFound() : Ok(res);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
        => await _mediator.Send(new DeleteFamiliaMaterialCommand(id), ct) ? NoContent() : NotFound();
}
