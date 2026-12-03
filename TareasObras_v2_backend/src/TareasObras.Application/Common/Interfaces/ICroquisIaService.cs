using TareasObras.Application.Features.Pedidos.DTOs;

namespace TareasObras.Application.Common.Interfaces;

public interface ICroquisIaService
{
    Task<(GeometriaCroquisDto Geometria, bool UsadoModoRespaldo)> AnalizarCroquisAsync(
        Stream imageStream,
        string mimeType,
        decimal? anchoHintMm = null,
        decimal? altoHintMm = null,
        CancellationToken ct = default);

    string GenerarSvgLimpio(GeometriaCroquisDto geometria, string? referenciaCara = null);

    string ExportarDxf(GeometriaCroquisDto geometria);
}
