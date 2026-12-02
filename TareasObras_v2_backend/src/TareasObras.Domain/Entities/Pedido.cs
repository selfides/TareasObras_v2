using System.ComponentModel.DataAnnotations.Schema;
using TareasObras.Domain.Common;
using TareasObras.Domain.Enums;

namespace TareasObras.Domain.Entities;

public class Pedido : BaseEntity
{
    public string Numero { get; private set; } = string.Empty;
    public Guid? ObraId { get; private set; }
    public Guid? ProveedorId { get; private set; }
    public EstadoPedido Estado { get; private set; } = EstadoPedido.Borrador;
    public OrigenPedido Origen { get; private set; } = OrigenPedido.Manual;
    public DateTime FechaPedido { get; private set; } = DateTime.UtcNow.Date;
    public DateTime? FechaEntregaPrevista { get; private set; }
    public DateTime? FechaRecepcion { get; private set; }
    public string? DireccionEntrega { get; private set; }
    public string? ReferenciaProveedor { get; private set; }
    public string? Observaciones { get; private set; }

    public Obra? Obra { get; private set; }
    public Proveedor? Proveedor { get; private set; }
    public ICollection<LineaPedido> Lineas { get; private set; } = new List<LineaPedido>();

    private Pedido() { }

    private static DateTime NormalizeUtcDate(DateTime dt) => DateTime.SpecifyKind(dt.Date, DateTimeKind.Utc);
    private static DateTime? NormalizeUtcDate(DateTime? dt) => dt.HasValue ? DateTime.SpecifyKind(dt.Value.Date, DateTimeKind.Utc) : null;

    public static Pedido Create(
        string numero,
        Guid? obraId,
        Guid? proveedorId,
        DateTime fechaPedido,
        DateTime? fechaEntregaPrevista = null,
        string? direccionEntrega = null,
        string? referenciaProveedor = null,
        string? observaciones = null,
        OrigenPedido origen = OrigenPedido.Manual)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(numero);

        return new Pedido
        {
            Numero = numero.Trim(),
            ObraId = obraId,
            ProveedorId = proveedorId,
            Estado = EstadoPedido.Borrador,
            Origen = obraId is null && origen == OrigenPedido.Manual ? OrigenPedido.ReposicionStock : origen,
            FechaPedido = NormalizeUtcDate(fechaPedido),
            FechaEntregaPrevista = NormalizeUtcDate(fechaEntregaPrevista),
            DireccionEntrega = direccionEntrega?.Trim(),
            ReferenciaProveedor = referenciaProveedor?.Trim(),
            Observaciones = observaciones?.Trim()
        };
    }

    public void Update(
        Guid? obraId,
        Guid? proveedorId,
        DateTime fechaPedido,
        DateTime? fechaEntregaPrevista,
        string? direccionEntrega,
        string? referenciaProveedor,
        string? observaciones)
    {
        ObraId = obraId;
        ProveedorId = proveedorId;
        FechaPedido = NormalizeUtcDate(fechaPedido);
        FechaEntregaPrevista = NormalizeUtcDate(fechaEntregaPrevista);
        DireccionEntrega = direccionEntrega?.Trim();
        ReferenciaProveedor = referenciaProveedor?.Trim();
        Observaciones = observaciones?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void CambiarEstado(EstadoPedido nuevoEstado)
    {
        Estado = nuevoEstado;
        if (nuevoEstado == EstadoPedido.Recibido && !FechaRecepcion.HasValue)
            FechaRecepcion = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarcarRecepcion(DateTime? fechaRecepcion = null)
    {
        var lineasActivas = Lineas.Where(l => !l.IsDeleted).ToList();
        if (lineasActivas.Count == 0) return;

        var todasRecibidas = lineasActivas.All(l => l.CantidadRecibida >= l.Cantidad);
        var algunaRecibida = lineasActivas.Any(l => l.CantidadRecibida > 0);

        if (todasRecibidas)
        {
            Estado = EstadoPedido.Recibido;
            FechaRecepcion = fechaRecepcion.HasValue
                ? NormalizeUtcDate(fechaRecepcion.Value)
                : DateTime.UtcNow;
        }
        else if (algunaRecibida)
        {
            Estado = EstadoPedido.RecibidoParcial;
        }

        UpdatedAt = DateTime.UtcNow;
    }

    [NotMapped]
    public decimal TotalEstimado => Lineas.Where(l => !l.IsDeleted).Sum(l => l.ImporteEstimado ?? 0m);

    [NotMapped]
    public decimal CantidadTotalPedida => Lineas.Where(l => !l.IsDeleted).Sum(l => l.Cantidad);

    [NotMapped]
    public decimal CantidadTotalRecibida => Lineas.Where(l => !l.IsDeleted).Sum(l => l.CantidadRecibida);

    [NotMapped]
    public decimal PorcentajeRecepcion => CantidadTotalPedida > 0
        ? Math.Min(100m, Math.Round((CantidadTotalRecibida / CantidadTotalPedida) * 100m, 1))
        : 0m;

    [NotMapped]
    public bool TienePendientes => Lineas.Any(l => !l.IsDeleted && l.CantidadRecibida < l.Cantidad);
}

public class LineaPedido : BaseEntity
{
    public Guid PedidoId { get; private set; }
    public int Orden { get; private set; }
    public Guid FamiliaMaterialId { get; private set; }
    public TipoLineaPedido Tipo { get; private set; }
    public Guid? ArticuloCatalogoId { get; private set; }
    public string? Referencia { get; private set; }
    public string Descripcion { get; private set; } = string.Empty;
    public string? Material { get; private set; }

    // Acabado exterior / único y acabado interior (soporte bicolor)
    public Guid? AcabadoId { get; private set; }
    public string? AcabadoTexto { get; private set; }
    public Guid? AcabadoInteriorId { get; private set; }
    public string? AcabadoInteriorTexto { get; private set; }

    public decimal Cantidad { get; private set; }
    public decimal CantidadRecibida { get; private set; }
    public string Unidad { get; private set; } = "ud";

    // Medidas físicas en milímetros (mm)
    public decimal? LargoMm { get; private set; }
    public decimal? AnchoMm { get; private set; }
    public decimal? AltoMm { get; private set; }
    public decimal? EspesorMm { get; private set; }

    // Peso y precio
    public decimal? PesoUnitarioKg { get; private set; }
    public decimal? PesoTotalKg { get; private set; }
    public decimal? PrecioUnitario { get; private set; }
    public UnidadPrecioPedido UnidadPrecio { get; private set; } = UnidadPrecioPedido.PorUnidad;

    // Trazabilidad y formas especiales
    public Guid? LineaPartidaId { get; private set; }
    public bool TieneFormaEspecial { get; private set; }
    public string? FormaTipo { get; private set; }
    public string? Observaciones { get; private set; }

    public Pedido Pedido { get; private set; } = null!;
    public FamiliaMaterial FamiliaMaterial { get; private set; } = null!;
    public ArticuloCatalogo? ArticuloCatalogo { get; private set; }
    public Acabado? Acabado { get; private set; }
    public Acabado? AcabadoInterior { get; private set; }
    public LineaPartida? LineaPartida { get; private set; }
    public ICollection<AdjuntoLineaPedido> Adjuntos { get; private set; } = new List<AdjuntoLineaPedido>();

    private LineaPedido() { }

    public static LineaPedido Create(
        Guid pedidoId,
        int orden,
        Guid familiaMaterialId,
        TipoLineaPedido tipo,
        string descripcion,
        decimal cantidad,
        string unidad,
        Guid? articuloCatalogoId = null,
        string? referencia = null,
        string? material = null,
        Guid? acabadoId = null,
        string? acabadoTexto = null,
        Guid? acabadoInteriorId = null,
        string? acabadoInteriorTexto = null,
        decimal? largoMm = null,
        decimal? anchoMm = null,
        decimal? altoMm = null,
        decimal? espesorMm = null,
        decimal? pesoUnitarioKg = null,
        decimal? pesoTotalKg = null,
        decimal? precioUnitario = null,
        UnidadPrecioPedido unidadPrecio = UnidadPrecioPedido.PorUnidad,
        Guid? lineaPartidaId = null,
        bool tieneFormaEspecial = false,
        string? formaTipo = null,
        string? observaciones = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);

        return new LineaPedido
        {
            PedidoId = pedidoId,
            Orden = orden,
            FamiliaMaterialId = familiaMaterialId,
            Tipo = tipo,
            ArticuloCatalogoId = articuloCatalogoId,
            Referencia = referencia?.Trim(),
            Descripcion = descripcion.Trim(),
            Material = material?.Trim(),
            AcabadoId = acabadoId,
            AcabadoTexto = acabadoTexto?.Trim(),
            AcabadoInteriorId = acabadoInteriorId,
            AcabadoInteriorTexto = acabadoInteriorTexto?.Trim(),
            Cantidad = cantidad,
            CantidadRecibida = 0,
            Unidad = string.IsNullOrWhiteSpace(unidad) ? "ud" : unidad.Trim(),
            LargoMm = largoMm,
            AnchoMm = anchoMm,
            AltoMm = altoMm,
            EspesorMm = espesorMm,
            PesoUnitarioKg = pesoUnitarioKg,
            PesoTotalKg = pesoTotalKg ?? (pesoUnitarioKg.HasValue ? Math.Round(pesoUnitarioKg.Value * cantidad, 3) : null),
            PrecioUnitario = precioUnitario,
            UnidadPrecio = unidadPrecio,
            LineaPartidaId = lineaPartidaId,
            TieneFormaEspecial = tieneFormaEspecial,
            FormaTipo = formaTipo?.Trim(),
            Observaciones = observaciones?.Trim()
        };
    }

    public void Update(
        int orden,
        Guid familiaMaterialId,
        TipoLineaPedido tipo,
        string descripcion,
        decimal cantidad,
        string unidad,
        Guid? articuloCatalogoId,
        string? referencia,
        string? material,
        Guid? acabadoId,
        string? acabadoTexto,
        Guid? acabadoInteriorId,
        string? acabadoInteriorTexto,
        decimal? largoMm,
        decimal? anchoMm,
        decimal? altoMm,
        decimal? espesorMm,
        decimal? pesoUnitarioKg,
        decimal? pesoTotalKg,
        decimal? precioUnitario,
        UnidadPrecioPedido unidadPrecio,
        Guid? lineaPartidaId,
        bool tieneFormaEspecial,
        string? formaTipo,
        string? observaciones)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);

        Orden = orden;
        FamiliaMaterialId = familiaMaterialId;
        Tipo = tipo;
        ArticuloCatalogoId = articuloCatalogoId;
        Referencia = referencia?.Trim();
        Descripcion = descripcion.Trim();
        Material = material?.Trim();
        AcabadoId = acabadoId;
        AcabadoTexto = acabadoTexto?.Trim();
        AcabadoInteriorId = acabadoInteriorId;
        AcabadoInteriorTexto = acabadoInteriorTexto?.Trim();
        Cantidad = cantidad;
        Unidad = string.IsNullOrWhiteSpace(unidad) ? "ud" : unidad.Trim();
        LargoMm = largoMm;
        AnchoMm = anchoMm;
        AltoMm = altoMm;
        EspesorMm = espesorMm;
        PesoUnitarioKg = pesoUnitarioKg;
        PesoTotalKg = pesoTotalKg ?? (pesoUnitarioKg.HasValue ? Math.Round(pesoUnitarioKg.Value * cantidad, 3) : null);
        PrecioUnitario = precioUnitario;
        UnidadPrecio = unidadPrecio;
        LineaPartidaId = lineaPartidaId;
        TieneFormaEspecial = tieneFormaEspecial;
        FormaTipo = formaTipo?.Trim();
        Observaciones = observaciones?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarcarFormaEspecial(bool tieneForma, string? formaTipo = null)
    {
        TieneFormaEspecial = tieneForma;
        if (!string.IsNullOrWhiteSpace(formaTipo))
            FormaTipo = formaTipo.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ActualizarMedidasEnvolventes(decimal? anchoMm, decimal? altoMm)
    {
        if (anchoMm.HasValue && anchoMm.Value > 0) AnchoMm = Math.Round(anchoMm.Value, 2);
        if (altoMm.HasValue && altoMm.Value > 0) AltoMm = Math.Round(altoMm.Value, 2);
        UpdatedAt = DateTime.UtcNow;
    }

    public void RegistrarRecepcion(decimal cantidadRecibidaAhora)
    {
        CantidadRecibida = Math.Max(0, CantidadRecibida + cantidadRecibidaAhora);
        UpdatedAt = DateTime.UtcNow;
    }

    [NotMapped]
    public decimal? MetrosLinealesTotales =>
        Tipo == TipoLineaPedido.Barra && LargoMm.HasValue
            ? Math.Round(Cantidad * (LargoMm.Value / 1000m), 3)
            : null;

    [NotMapped]
    public decimal? MetrosCuadradosUnitarios =>
        (Tipo == TipoLineaPedido.Vidrio || Tipo == TipoLineaPedido.Chapa) && AnchoMm.HasValue && AltoMm.HasValue
            ? Math.Round((AnchoMm.Value / 1000m) * (AltoMm.Value / 1000m), 4)
            : null;

    [NotMapped]
    public decimal? MetrosCuadradosTotales =>
        MetrosCuadradosUnitarios.HasValue
            ? Math.Round(MetrosCuadradosUnitarios.Value * Cantidad, 3)
            : null;

    [NotMapped]
    public decimal? ImporteEstimado
    {
        get
        {
            if (!PrecioUnitario.HasValue) return null;
            var factor = UnidadPrecio switch
            {
                UnidadPrecioPedido.PorMetroLineal => MetrosLinealesTotales ?? Cantidad,
                UnidadPrecioPedido.PorMetroCuadrado => MetrosCuadradosTotales ?? Cantidad,
                UnidadPrecioPedido.PorKg => PesoTotalKg ?? (PesoUnitarioKg.HasValue ? PesoUnitarioKg.Value * Cantidad : 0m),
                _ => Cantidad
            };
            return Math.Round(factor * PrecioUnitario.Value, 2);
        }
    }
}

public class AdjuntoLineaPedido : BaseEntity
{
    public Guid LineaPedidoId { get; private set; }
    public TipoOrigenAdjunto TipoOrigen { get; private set; } = TipoOrigenAdjunto.ArchivoDefinido;
    public string NombreArchivoOriginal { get; private set; } = string.Empty;
    public string MimeType { get; private set; } = "application/octet-stream";
    public string? ArchivoOriginalUrl { get; private set; }
    public string? GeometriaJson { get; private set; }
    public string? SvgLimpio { get; private set; }
    public string? ReferenciaCara { get; private set; }
    public string? Observaciones { get; private set; }

    public LineaPedido LineaPedido { get; private set; } = null!;

    private AdjuntoLineaPedido() { }

    public static AdjuntoLineaPedido Create(
        Guid lineaPedidoId,
        TipoOrigenAdjunto tipoOrigen,
        string nombreArchivoOriginal,
        string mimeType,
        string? archivoOriginalUrl,
        string? geometriaJson = null,
        string? svgLimpio = null,
        string? referenciaCara = null,
        string? observaciones = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreArchivoOriginal);

        return new AdjuntoLineaPedido
        {
            LineaPedidoId = lineaPedidoId,
            TipoOrigen = tipoOrigen,
            NombreArchivoOriginal = nombreArchivoOriginal.Trim(),
            MimeType = string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType.Trim(),
            ArchivoOriginalUrl = archivoOriginalUrl?.Trim(),
            GeometriaJson = geometriaJson,
            SvgLimpio = svgLimpio,
            ReferenciaCara = referenciaCara?.Trim(),
            Observaciones = observaciones?.Trim()
        };
    }

    public void Update(string? referenciaCara, string? observaciones, string? geometriaJson = null, string? svgLimpio = null)
    {
        ReferenciaCara = referenciaCara?.Trim();
        Observaciones = observaciones?.Trim();
        if (geometriaJson is not null) GeometriaJson = geometriaJson;
        if (svgLimpio is not null) SvgLimpio = svgLimpio;
        UpdatedAt = DateTime.UtcNow;
    }
}
