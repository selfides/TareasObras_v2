using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Application.Features.Pedidos.DTOs;

namespace TareasObras.Infrastructure.Services;

public class GeminiCroquisIaService : ICroquisIaService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<GeminiCroquisIaService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public GeminiCroquisIaService(HttpClient httpClient, IConfiguration config, ILogger<GeminiCroquisIaService> logger)
        => (_httpClient, _config, _logger) = (httpClient, config, logger);

    public async Task<(GeometriaCroquisDto Geometria, bool UsadoModoRespaldo)> AnalizarCroquisAsync(
        Stream imageStream,
        string mimeType,
        decimal? anchoHintMm = null,
        decimal? altoHintMm = null,
        CancellationToken ct = default)
    {
        var apiKey = _config["AiSettings:GeminiApiKey"]
                     ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                     ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        var model = _config["AiSettings:Model"] ?? "gemini-2.0-flash";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogInformation("No hay API Key de Gemini configurada. Generando geometría base editable para el croquis.");
            return (BuildFallback(anchoHintMm, altoHintMm, "Sin API Key de Gemini: se ha generado un contorno base editable."), true);
        }

        try
        {
            var geom = await CallGeminiAsync(imageStream, mimeType, apiKey, model, anchoHintMm, altoHintMm, ct);
            return (NormalizeGeometria(geom), false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analizando croquis a mano alzada con Gemini Vision. Usando contorno base editable.");
            return (BuildFallback(anchoHintMm, altoHintMm, $"No se pudo interpretar automáticamente el croquis ({ex.Message}). Ajusta los vértices manualmente."), true);
        }
    }

    private async Task<GeometriaCroquisDto> CallGeminiAsync(
        Stream imageStream,
        string mimeType,
        string apiKey,
        string model,
        decimal? anchoHintMm,
        decimal? altoHintMm,
        CancellationToken ct)
    {
        if (imageStream.CanSeek) imageStream.Position = 0;
        using var ms = new MemoryStream();
        await imageStream.CopyToAsync(ms, ct);
        var base64 = Convert.ToBase64String(ms.ToArray());

        var hintText = anchoHintMm.HasValue && altoHintMm.HasValue
            ? $"Como referencia, la línea tiene medidas indicadas de {anchoHintMm:0.##} x {altoHintMm:0.##} mm."
            : "Si las cotas están en cm o metros, conviértelas siempre a milímetros (mm).";

        var prompt = $$"""
            Eres un delineante técnico de carpintería metálica y cristalería.
            Analiza este croquis hecho a mano alzada de un vidrio o chapa con forma y conviértelo en un polígono limpio de líneas rectas en MILÍMETROS (mm).
            {{hintText}}

            Reglas estrictas:
            1. Devuelve SOLO un JSON válido (sin markdown ni texto adicional).
            2. Usa un sistema de coordenadas cartesianas con origen (0, 0) en la esquina inferior izquierda, X hacia la derecha y Y hacia arriba.
            3. Ordena los vértices en sentido antihorario recorriendo el contorno exterior del vidrio/chapa.
            4. Respeta las cotas escritas en el dibujo. Si alguna medida falta o es dudosa, indícalo en "avisos".
            5. "tipoForma" debe ser uno de: "Trapecio", "Triángulo", "Chaflán", "Escote", "Polígono", "PlegadoChapa", "Rectángulo".

            Esquema JSON exacto:
            {
              "tipoForma": "Trapecio",
              "anchoMm": 1200,
              "altoMm": 1500,
              "cerrado": true,
              "vertices": [
                { "x": 0, "y": 0 },
                { "x": 1200, "y": 0 },
                { "x": 1200, "y": 1500 },
                { "x": 0, "y": 900 }
              ],
              "avisos": ["Verificar cota lateral izquierda"],
              "notasDetectadas": "Canto pulido en lado inclinado"
            }
            """;

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = prompt },
                        new { inline_data = new { mime_type = mimeType, data = base64 } }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                responseMimeType = "application/json"
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";
        using var resp = await _httpClient.PostAsJsonAsync(url, payload, ct);
        resp.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException("Respuesta vacía de Gemini.");

        var cleaned = text.Trim();
        if (cleaned.StartsWith("```"))
        {
            var firstNewLine = cleaned.IndexOf('\n');
            if (firstNewLine > 0) cleaned = cleaned[(firstNewLine + 1)..];
            if (cleaned.EndsWith("```")) cleaned = cleaned[..^3];
            cleaned = cleaned.Trim();
        }

        var parsed = JsonSerializer.Deserialize<GeometriaCroquisDto>(cleaned, JsonOpts);
        if (parsed is null || parsed.Vertices is null || parsed.Vertices.Count < 3)
            throw new InvalidOperationException("La IA no devolvió al menos 3 vértices válidos.");

        return parsed;
    }

    public string GenerarSvgLimpio(GeometriaCroquisDto geometria, string? referenciaCara = null)
    {
        var g = NormalizeGeometria(geometria);
        var pts = g.Vertices;
        if (pts.Count < 2) return string.Empty;

        var maxX = pts.Max(p => p.X);
        var maxY = pts.Max(p => p.Y);
        var w = Math.Max(10.0, maxX);
        var h = Math.Max(10.0, maxY);
        var maxDim = Math.Max(w, h);
        var pad = maxDim * 0.18;
        var stroke = Math.Max(1.0, maxDim * 0.008);
        var fontSize = Math.Max(11.0, maxDim * 0.042);

        double MapX(double x) => x;
        double MapY(double y) => h - y;
        static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{F(-pad)} {F(-pad)} {F(w + pad * 2)} {F(h + pad * 2.2)}\" class=\"w-full h-full\">");

        // Rectángulo envolvente discontinuo
        sb.Append($"<rect x=\"0\" y=\"0\" width=\"{F(w)}\" height=\"{F(h)}\" fill=\"none\" stroke=\"#cbd5e1\" stroke-width=\"{F(stroke * 0.6)}\" stroke-dasharray=\"{F(stroke * 4)} {F(stroke * 3)}\" />");

        // Polígono / polilínea limpia a líneas rectas
        var pointsAttr = string.Join(" ", pts.Select(p => $"{F(MapX(p.X))},{F(MapY(p.Y))}"));
        if (g.Cerrado && pts.Count >= 3)
            sb.Append($"<polygon points=\"{pointsAttr}\" fill=\"#eff6ff\" fill-opacity=\"0.55\" stroke=\"#0f172a\" stroke-width=\"{F(stroke * 1.2)}\" stroke-linejoin=\"round\" />");
        else
            sb.Append($"<polyline points=\"{pointsAttr}\" fill=\"none\" stroke=\"#0f172a\" stroke-width=\"{F(stroke * 1.2)}\" stroke-linejoin=\"round\" stroke-linecap=\"round\" />");

        // Cotas de cada segmento en mm
        var segCount = g.Cerrado ? pts.Count : pts.Count - 1;
        for (var i = 0; i < segCount; i++)
        {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Count];
            var len = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2));
            if (len < 1) continue;

            var mx = MapX((a.X + b.X) / 2.0);
            var my = MapY((a.Y + b.Y) / 2.0);
            sb.Append($"<text x=\"{F(mx)}\" y=\"{F(my - fontSize * 0.25)}\" text-anchor=\"middle\" font-size=\"{F(fontSize * 0.85)}\" font-family=\"monospace\" font-weight=\"600\" fill=\"#1d4ed8\">{Math.Round(len, 1).ToString("0.#", CultureInfo.InvariantCulture)}</text>");
        }

        // Vértices numerados
        for (var i = 0; i < pts.Count; i++)
        {
            var px = MapX(pts[i].X);
            var py = MapY(pts[i].Y);
            sb.Append($"<circle cx=\"{F(px)}\" cy=\"{F(py)}\" r=\"{F(stroke * 1.8)}\" fill=\"#2563eb\" />");
            sb.Append($"<text x=\"{F(px + stroke * 2.5)}\" y=\"{F(py - stroke * 2)}\" font-size=\"{F(fontSize * 0.7)}\" font-family=\"sans-serif\" fill=\"#475569\">V{i + 1}</text>");
        }

        // Cotas envolventes totales
        sb.Append($"<text x=\"{F(w / 2)}\" y=\"{F(h + pad * 0.65)}\" text-anchor=\"middle\" font-size=\"{F(fontSize)}\" font-family=\"monospace\" fill=\"#0f172a\">Ancho: {g.AnchoMm.ToString("0.##", CultureInfo.InvariantCulture)} mm</text>");
        sb.Append($"<text x=\"{F(w + pad * 0.6)}\" y=\"{F(h / 2)}\" text-anchor=\"middle\" font-size=\"{F(fontSize)}\" font-family=\"monospace\" fill=\"#0f172a\" transform=\"rotate(-90 {F(w + pad * 0.6)} {F(h / 2)})\">Alto: {g.AltoMm.ToString("0.##", CultureInfo.InvariantCulture)} mm</text>");

        if (!string.IsNullOrWhiteSpace(referenciaCara))
        {
            var safeCara = System.Net.WebUtility.HtmlEncode(referenciaCara);
            sb.Append($"<text x=\"{F(w / 2)}\" y=\"{F(h + pad * 1.15)}\" text-anchor=\"middle\" font-size=\"{F(fontSize * 0.85)}\" font-family=\"sans-serif\" font-weight=\"700\" fill=\"#b45309\">{safeCara}</text>");
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    public string ExportarDxf(GeometriaCroquisDto geometria)
    {
        var g = NormalizeGeometria(geometria);
        var pts = g.Vertices;
        static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.AppendLine("0");
        sb.AppendLine("SECTION");
        sb.AppendLine("2");
        sb.AppendLine("HEADER");
        sb.AppendLine("9");
        sb.AppendLine("$INSUNITS");
        sb.AppendLine("70");
        sb.AppendLine("4"); // 4 = Milímetros en estándar DXF
        sb.AppendLine("0");
        sb.AppendLine("ENDSEC");
        sb.AppendLine("0");
        sb.AppendLine("SECTION");
        sb.AppendLine("2");
        sb.AppendLine("ENTITIES");

        var segCount = g.Cerrado ? pts.Count : pts.Count - 1;
        for (var i = 0; i < segCount; i++)
        {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Count];
            sb.AppendLine("0");
            sb.AppendLine("LINE");
            sb.AppendLine("8");
            sb.AppendLine("CONTORNO");
            sb.AppendLine("10");
            sb.AppendLine(F(a.X));
            sb.AppendLine("20");
            sb.AppendLine(F(a.Y));
            sb.AppendLine("30");
            sb.AppendLine("0.0");
            sb.AppendLine("11");
            sb.AppendLine(F(b.X));
            sb.AppendLine("21");
            sb.AppendLine(F(b.Y));
            sb.AppendLine("31");
            sb.AppendLine("0.0");
        }

        sb.AppendLine("0");
        sb.AppendLine("ENDSEC");
        sb.AppendLine("0");
        sb.AppendLine("EOF");
        return sb.ToString();
    }

    private static GeometriaCroquisDto NormalizeGeometria(GeometriaCroquisDto g)
    {
        var verts = (g.Vertices ?? new List<VerticeCroquisDto>()).ToList();
        if (verts.Count == 0)
            return BuildFallback(g.AnchoMm > 0 ? g.AnchoMm : 1000m, g.AltoMm > 0 ? g.AltoMm : 1000m, null);

        var minX = verts.Min(v => v.X);
        var minY = verts.Min(v => v.Y);
        var norm = verts.Select(v => new VerticeCroquisDto(
            Math.Round(v.X - minX, 2),
            Math.Round(v.Y - minY, 2))).ToList();

        var ancho = Math.Round((decimal)norm.Max(v => v.X), 2);
        var alto = Math.Round((decimal)norm.Max(v => v.Y), 2);

        return g with
        {
            TipoForma = string.IsNullOrWhiteSpace(g.TipoForma) ? "Polígono" : g.TipoForma.Trim(),
            AnchoMm = ancho > 0 ? ancho : g.AnchoMm,
            AltoMm = alto > 0 ? alto : g.AltoMm,
            Vertices = norm
        };
    }

    private static GeometriaCroquisDto BuildFallback(decimal? anchoHint, decimal? altoHint, string? aviso)
    {
        var w = (double)(anchoHint.HasValue && anchoHint > 0 ? anchoHint.Value : 1000m);
        var h = (double)(altoHint.HasValue && altoHint > 0 ? altoHint.Value : 1000m);
        return new GeometriaCroquisDto(
            "Polígono",
            (decimal)w,
            (decimal)h,
            new List<VerticeCroquisDto>
            {
                new(0, 0),
                new(w, 0),
                new(w, h),
                new(0, h)
            },
            true,
            string.IsNullOrWhiteSpace(aviso) ? new List<string>() : new List<string> { aviso },
            null);
    }
}
