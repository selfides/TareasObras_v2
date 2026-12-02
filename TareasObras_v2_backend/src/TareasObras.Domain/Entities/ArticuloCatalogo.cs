using TareasObras.Domain.Common;
using TareasObras.Domain.Enums;

namespace TareasObras.Domain.Entities;

public class ArticuloCatalogo : BaseEntity
{
    public Guid FamiliaMaterialId { get; private set; }
    public Guid? ProveedorHabitualId { get; private set; }
    public string Referencia { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public string UnidadBase { get; private set; } = "ud";
    public UnidadPrecioPedido UnidadPrecioDefecto { get; private set; } = UnidadPrecioPedido.PorUnidad;
    public decimal? PrecioCosteBase { get; private set; }
    public bool Activo { get; private set; } = true;

    // Parámetros técnicos 1D (Barras / Perfiles)
    public decimal? LargoComercialMm { get; private set; }
    public decimal? PesoKgPorMetro { get; private set; }
    public decimal? DespunteMm { get; private set; }
    public bool EsPerfilBicolor { get; private set; }

    // Parámetros técnicos 2D (Chapas / Cizalla)
    public decimal? AnchoComercialMm { get; private set; }
    public decimal? AltoComercialMm { get; private set; }
    public decimal? EspesorMm { get; private set; }
    public decimal? PesoKgPorM2 { get; private set; }
    public bool TieneSentidoVeta { get; private set; }

    // Parámetros técnicos Vidrio
    public decimal? MinimoFacturableM2 { get; private set; }

    // Parámetros Accesorio
    public int? UnidadesPorEnvase { get; private set; }

    public FamiliaMaterial FamiliaMaterial { get; private set; } = null!;
    public Proveedor? ProveedorHabitual { get; private set; }

    private ArticuloCatalogo() { }

    public static ArticuloCatalogo Create(
        Guid familiaMaterialId,
        string referencia,
        string descripcion,
        string unidadBase = "ud",
        UnidadPrecioPedido unidadPrecioDefecto = UnidadPrecioPedido.PorUnidad,
        Guid? proveedorHabitualId = null,
        decimal? precioCosteBase = null,
        decimal? largoComercialMm = null,
        decimal? pesoKgPorMetro = null,
        decimal? despunteMm = null,
        bool esPerfilBicolor = false,
        decimal? anchoComercialMm = null,
        decimal? altoComercialMm = null,
        decimal? espesorMm = null,
        decimal? pesoKgPorM2 = null,
        bool tieneSentidoVeta = false,
        decimal? minimoFacturableM2 = null,
        int? unidadesPorEnvase = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(referencia);
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);

        return new ArticuloCatalogo
        {
            FamiliaMaterialId = familiaMaterialId,
            ProveedorHabitualId = proveedorHabitualId,
            Referencia = referencia.Trim(),
            Descripcion = descripcion.Trim(),
            UnidadBase = string.IsNullOrWhiteSpace(unidadBase) ? "ud" : unidadBase.Trim(),
            UnidadPrecioDefecto = unidadPrecioDefecto,
            PrecioCosteBase = precioCosteBase,
            Activo = true,
            LargoComercialMm = largoComercialMm,
            PesoKgPorMetro = pesoKgPorMetro,
            DespunteMm = despunteMm,
            EsPerfilBicolor = esPerfilBicolor,
            AnchoComercialMm = anchoComercialMm,
            AltoComercialMm = altoComercialMm,
            EspesorMm = espesorMm,
            PesoKgPorM2 = pesoKgPorM2,
            TieneSentidoVeta = tieneSentidoVeta,
            MinimoFacturableM2 = minimoFacturableM2,
            UnidadesPorEnvase = unidadesPorEnvase
        };
    }

    public void Update(
        Guid familiaMaterialId,
        string referencia,
        string descripcion,
        string unidadBase,
        UnidadPrecioPedido unidadPrecioDefecto,
        Guid? proveedorHabitualId,
        decimal? precioCosteBase,
        bool activo,
        decimal? largoComercialMm,
        decimal? pesoKgPorMetro,
        decimal? despunteMm,
        bool esPerfilBicolor,
        decimal? anchoComercialMm,
        decimal? altoComercialMm,
        decimal? espesorMm,
        decimal? pesoKgPorM2,
        bool tieneSentidoVeta,
        decimal? minimoFacturableM2,
        int? unidadesPorEnvase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(referencia);
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);

        FamiliaMaterialId = familiaMaterialId;
        ProveedorHabitualId = proveedorHabitualId;
        Referencia = referencia.Trim();
        Descripcion = descripcion.Trim();
        UnidadBase = string.IsNullOrWhiteSpace(unidadBase) ? "ud" : unidadBase.Trim();
        UnidadPrecioDefecto = unidadPrecioDefecto;
        PrecioCosteBase = precioCosteBase;
        Activo = activo;
        LargoComercialMm = largoComercialMm;
        PesoKgPorMetro = pesoKgPorMetro;
        DespunteMm = despunteMm;
        EsPerfilBicolor = esPerfilBicolor;
        AnchoComercialMm = anchoComercialMm;
        AltoComercialMm = altoComercialMm;
        EspesorMm = espesorMm;
        PesoKgPorM2 = pesoKgPorM2;
        TieneSentidoVeta = tieneSentidoVeta;
        MinimoFacturableM2 = minimoFacturableM2;
        UnidadesPorEnvase = unidadesPorEnvase;
        UpdatedAt = DateTime.UtcNow;
    }
}
