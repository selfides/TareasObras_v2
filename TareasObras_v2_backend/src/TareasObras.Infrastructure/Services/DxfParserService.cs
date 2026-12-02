using System.Globalization;
using System.Text;
using System.Text.Json;
using TareasObras.Application.Common.Interfaces;

namespace TareasObras.Infrastructure.Services;

/// <summary>
/// Parser ligero de archivos DXF ASCII (LINE, LWPOLYLINE, ARC, CIRCLE)
/// que extrae el rectángulo envolvente (AnchoMm × AltoMm), geometría JSON y previsualización SVG limpia.
/// </summary>
public class DxfParserService : IDxfParserService
{
    private record DxfLine(double X1, double Y1, double X2, double Y2);
    private record DxfArc(double Cx, double Cy, double R, double StartDeg, double EndDeg);
    private record DxfCircle(double Cx, double Cy, double R);

    public async Task<DxfParseResult> ParseAsync(Stream dxfStream, CancellationToken ct = default)
    {
        try
        {
            if (dxfStream.CanSeek) dxfStream.Position = 0;

            using var reader = new StreamReader(dxfStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var rawLines = new List<string>();
            while (!reader.EndOfStream)
            {
                ct.ThrowIfCancellationRequested();
                var line = await reader.ReadLineAsync(ct);
                if (line is not null) rawLines.Add(line.Trim());
            }

            if (rawLines.Count < 4)
                return new DxfParseResult(false, null, null, null, null, 0, "El archivo DXF está vacío o no tiene formato ASCII válido.");

            var lines = new List<DxfLine>();
            var arcs = new List<DxfArc>();
            var circles = new List<DxfCircle>();

            var inEntities = false;
            var i = 0;
            while (i + 1 < rawLines.Count)
            {
                var code = rawLines[i];
                var value = rawLines[i + 1];
                i += 2;

                if (code == "0" && value == "SECTION")
                {
                    if (i + 1 < rawLines.Count && rawLines[i] == "2")
                    {
                        inEntities = rawLines[i + 1].Equals("ENTITIES", StringComparison.OrdinalIgnoreCase);
                        i += 2;
                    }
                    continue;
                }

                if (code == "0" && value == "ENDSEC")
                {
                    inEntities = false;
                    continue;
                }

                if (!inEntities || code != "0") continue;

                var entityType = value.ToUpperInvariant();
                if (entityType == "LINE")
                {
                    double x1 = 0, y1 = 0, x2 = 0, y2 = 0;
                    while (i + 1 < rawLines.Count && rawLines[i] != "0")
                    {
                        var c = rawLines[i];
                        var v = rawLines[i + 1];
                        i += 2;
                        switch (c)
                        {
                            case "10": x1 = ParseDouble(v); break;
                            case "20": y1 = ParseDouble(v); break;
                            case "11": x2 = ParseDouble(v); break;
                            case "21": y2 = ParseDouble(v); break;
                        }
                    }
                    lines.Add(new DxfLine(x1, y1, x2, y2));
                }
                else if (entityType == "LWPOLYLINE")
                {
                    var pts = new List<(double X, double Y)>();
                    bool closed = false;
                    double? curX = null;
                    while (i + 1 < rawLines.Count && rawLines[i] != "0")
                    {
                        var c = rawLines[i];
                        var v = rawLines[i + 1];
                        i += 2;
                        switch (c)
                        {
                            case "70":
                                if (int.TryParse(v, out var flags) && (flags & 1) == 1) closed = true;
                                break;
                            case "10":
                                curX = ParseDouble(v);
                                break;
                            case "20":
                                if (curX.HasValue)
                                {
                                    pts.Add((curX.Value, ParseDouble(v)));
                                    curX = null;
                                }
                                break;
                        }
                    }
                    for (var p = 0; p < pts.Count - 1; p++)
                        lines.Add(new DxfLine(pts[p].X, pts[p].Y, pts[p + 1].X, pts[p + 1].Y));
                    if (closed && pts.Count > 2)
                        lines.Add(new DxfLine(pts[^1].X, pts[^1].Y, pts[0].X, pts[0].Y));
                }
                else if (entityType == "ARC")
                {
                    double cx = 0, cy = 0, r = 0, start = 0, end = 360;
                    while (i + 1 < rawLines.Count && rawLines[i] != "0")
                    {
                        var c = rawLines[i];
                        var v = rawLines[i + 1];
                        i += 2;
                        switch (c)
                        {
                            case "10": cx = ParseDouble(v); break;
                            case "20": cy = ParseDouble(v); break;
                            case "40": r = ParseDouble(v); break;
                            case "50": start = ParseDouble(v); break;
                            case "51": end = ParseDouble(v); break;
                        }
                    }
                    if (r > 0) arcs.Add(new DxfArc(cx, cy, r, start, end));
                }
                else if (entityType == "CIRCLE")
                {
                    double cx = 0, cy = 0, r = 0;
                    while (i + 1 < rawLines.Count && rawLines[i] != "0")
                    {
                        var c = rawLines[i];
                        var v = rawLines[i + 1];
                        i += 2;
                        switch (c)
                        {
                            case "10": cx = ParseDouble(v); break;
                            case "20": cy = ParseDouble(v); break;
                            case "40": r = ParseDouble(v); break;
                        }
                    }
                    if (r > 0) circles.Add(new DxfCircle(cx, cy, r));
                }
            }

            var totalEntities = lines.Count + arcs.Count + circles.Count;
            if (totalEntities == 0)
                return new DxfParseResult(false, null, null, null, null, 0, "No se encontraron entidades geométricas (LINE, LWPOLYLINE, ARC, CIRCLE) en el DXF.");

            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;

            void Expand(double x, double y)
            {
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            foreach (var l in lines)
            {
                Expand(l.X1, l.Y1);
                Expand(l.X2, l.Y2);
            }

            foreach (var c in circles)
            {
                Expand(c.Cx - c.R, c.Cy - c.R);
                Expand(c.Cx + c.R, c.Cy + c.R);
            }

            foreach (var a in arcs)
            {
                // Muestreo de 16 puntos del arco para bounding box preciso
                var sweep = a.EndDeg - a.StartDeg;
                if (sweep <= 0) sweep += 360;
                for (var s = 0; s <= 16; s++)
                {
                    var rad = (a.StartDeg + sweep * s / 16.0) * Math.PI / 180.0;
                    Expand(a.Cx + a.R * Math.Cos(rad), a.Cy + a.R * Math.Sin(rad));
                }
            }

            var width = Math.Max(0, maxX - minX);
            var height = Math.Max(0, maxY - minY);
            var anchoMm = Math.Round((decimal)width, 2);
            var altoMm = Math.Round((decimal)height, 2);

            var svg = BuildSvg(lines, arcs, circles, minX, minY, maxX, maxY, anchoMm, altoMm);

            var geometria = new
            {
                origen = "DXF",
                anchoMm,
                altoMm,
                totalEntidades = totalEntities,
                lineas = lines.Take(500).Select(l => new
                {
                    x1 = Math.Round(l.X1 - minX, 2),
                    y1 = Math.Round(l.Y1 - minY, 2),
                    x2 = Math.Round(l.X2 - minX, 2),
                    y2 = Math.Round(l.Y2 - minY, 2)
                }),
                arcos = arcs.Take(200).Select(a => new
                {
                    cx = Math.Round(a.Cx - minX, 2),
                    cy = Math.Round(a.Cy - minY, 2),
                    r = Math.Round(a.R, 2),
                    inicio = Math.Round(a.StartDeg, 2),
                    fin = Math.Round(a.EndDeg, 2)
                }),
                circulos = circles.Take(200).Select(c => new
                {
                    cx = Math.Round(c.Cx - minX, 2),
                    cy = Math.Round(c.Cy - minY, 2),
                    r = Math.Round(c.R, 2)
                })
            };

            var geometriaJson = JsonSerializer.Serialize(geometria);

            return new DxfParseResult(true, anchoMm, altoMm, svg, geometriaJson, totalEntities);
        }
        catch (Exception ex)
        {
            return new DxfParseResult(false, null, null, null, null, 0, $"Error al leer DXF: {ex.Message}");
        }
    }

    private static string BuildSvg(
        List<DxfLine> lines,
        List<DxfArc> arcs,
        List<DxfCircle> circles,
        double minX, double minY, double maxX, double maxY,
        decimal anchoMm, decimal altoMm)
    {
        var w = Math.Max(1.0, maxX - minX);
        var h = Math.Max(1.0, maxY - minY);
        var maxDim = Math.Max(w, h);
        var pad = maxDim * 0.14;
        var stroke = Math.Max(0.8, maxDim * 0.008);
        var fontSize = Math.Max(10, maxDim * 0.045);

        // DXF tiene Y hacia arriba; en SVG invertimos Y → ySvg = maxY - y
        double MapX(double x) => x - minX;
        double MapY(double y) => maxY - y;
        static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{F(-pad)} {F(-pad)} {F(w + pad * 2)} {F(h + pad * 2)}\" class=\"w-full h-full\">");

        // Rectángulo envolvente discontinuo
        sb.Append($"<rect x=\"0\" y=\"0\" width=\"{F(w)}\" height=\"{F(h)}\" fill=\"none\" stroke=\"#94a3b8\" stroke-width=\"{F(stroke * 0.6)}\" stroke-dasharray=\"{F(stroke * 4)} {F(stroke * 3)}\" />");

        // Líneas
        foreach (var l in lines)
        {
            sb.Append($"<line x1=\"{F(MapX(l.X1))}\" y1=\"{F(MapY(l.Y1))}\" x2=\"{F(MapX(l.X2))}\" y2=\"{F(MapY(l.Y2))}\" stroke=\"#0f172a\" stroke-width=\"{F(stroke)}\" stroke-linecap=\"round\" />");
        }

        // Círculos
        foreach (var c in circles)
        {
            sb.Append($"<circle cx=\"{F(MapX(c.Cx))}\" cy=\"{F(MapY(c.Cy))}\" r=\"{F(c.R)}\" fill=\"none\" stroke=\"#0f172a\" stroke-width=\"{F(stroke)}\" />");
        }

        // Arcos
        foreach (var a in arcs)
        {
            var sweep = a.EndDeg - a.StartDeg;
            if (sweep <= 0) sweep += 360;
            var startRad = a.StartDeg * Math.PI / 180.0;
            var endRad = a.EndDeg * Math.PI / 180.0;
            var sx = MapX(a.Cx + a.R * Math.Cos(startRad));
            var sy = MapY(a.Cy + a.R * Math.Sin(startRad));
            var ex = MapX(a.Cx + a.R * Math.Cos(endRad));
            var ey = MapY(a.Cy + a.R * Math.Sin(endRad));
            var largeArc = sweep > 180 ? 1 : 0;
            // En coordenadas invertidas Y, sentido CCW de DXF equivale a sweepFlag=0 en SVG
            sb.Append($"<path d=\"M {F(sx)} {F(sy)} A {F(a.R)} {F(a.R)} 0 {largeArc} 0 {F(ex)} {F(ey)}\" fill=\"none\" stroke=\"#0f172a\" stroke-width=\"{F(stroke)}\" />");
        }

        // Cotas envolventes (ancho abajo, alto a la derecha)
        sb.Append($"<text x=\"{F(w / 2)}\" y=\"{F(h + pad * 0.65)}\" text-anchor=\"middle\" font-size=\"{F(fontSize)}\" font-family=\"monospace\" fill=\"#2563eb\">{anchoMm.ToString("0.##", CultureInfo.InvariantCulture)} mm</text>");
        sb.Append($"<text x=\"{F(w + pad * 0.55)}\" y=\"{F(h / 2)}\" text-anchor=\"middle\" font-size=\"{F(fontSize)}\" font-family=\"monospace\" fill=\"#2563eb\" transform=\"rotate(-90 {F(w + pad * 0.55)} {F(h / 2)})\">{altoMm.ToString("0.##", CultureInfo.InvariantCulture)} mm</text>");

        sb.Append("</svg>");
        return sb.ToString();
    }

    private static double ParseDouble(string s)
        => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var val) ? val : 0.0;
}
