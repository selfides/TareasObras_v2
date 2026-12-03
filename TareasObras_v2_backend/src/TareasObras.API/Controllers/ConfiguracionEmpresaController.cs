using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TareasObras.Application.Features.ConfiguracionEmpresa;

namespace TareasObras.API.Controllers;

[Authorize]
[ApiController]
[Route("api/configuracion/empresa")]
public class ConfiguracionEmpresaController : ControllerBase
{
    private readonly IMediator _mediator;
    public ConfiguracionEmpresaController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetConfiguracionEmpresaQuery(), ct));

    [HttpPut]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update([FromBody] UpdateConfiguracionEmpresaCommand command, CancellationToken ct = default)
        => Ok(await _mediator.Send(command, ct));

    [HttpPost("logo")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadLogo(IFormFile file, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Debes seleccionar una imagen de logo válida.");

        await using var stream = file.OpenReadStream();
        var res = await _mediator.Send(new UploadLogoEmpresaCommand(
            stream,
            file.FileName,
            file.ContentType ?? "image/png"), ct);
        return Ok(res);
    }

    [HttpDelete("logo")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteLogo(CancellationToken ct = default)
        => Ok(await _mediator.Send(new DeleteLogoEmpresaCommand(), ct));
}
