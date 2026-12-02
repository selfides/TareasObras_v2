namespace TareasObras.Application.Common.Interfaces;

public record DxfParseResult(
    bool Exito,
    decimal? AnchoMm,
    decimal? AltoMm,
    string? SvgLimpio,
    string? GeometriaJson,
    int TotalEntidades,
    string? Error = null);

public interface IDxfParserService
{
    Task<DxfParseResult> ParseAsync(Stream dxfStream, CancellationToken ct = default);
}
