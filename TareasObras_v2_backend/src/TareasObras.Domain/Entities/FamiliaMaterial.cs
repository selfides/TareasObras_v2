using TareasObras.Domain.Common;
using TareasObras.Domain.Enums;

namespace TareasObras.Domain.Entities;

public class FamiliaMaterial : BaseEntity
{
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public Guid? FamiliaPadreId { get; private set; }
    public TipoLineaPedido TipoComportamiento { get; private set; }
    public string? MaterialDefecto { get; private set; }
    public string UnidadDefecto { get; private set; } = "ud";
    public UnidadPrecioPedido UnidadPrecioDefecto { get; private set; } = UnidadPrecioPedido.PorUnidad;
    public bool PermiteAcabado { get; private set; }
    public bool PermiteBicolor { get; private set; }
    public bool EsOptimizableCorte { get; private set; }
    public bool Activa { get; private set; } = true;
    public int Orden { get; private set; }

    public FamiliaMaterial? FamiliaPadre { get; private set; }
    public ICollection<FamiliaMaterial> Subfamilias { get; private set; } = new List<FamiliaMaterial>();

    private FamiliaMaterial() { }

    public static FamiliaMaterial Create(
        string codigo,
        string nombre,
        TipoLineaPedido tipoComportamiento,
        string? descripcion = null,
        Guid? familiaPadreId = null,
        string? materialDefecto = null,
        string unidadDefecto = "ud",
        UnidadPrecioPedido unidadPrecioDefecto = UnidadPrecioPedido.PorUnidad,
        bool permiteAcabado = true,
        bool permiteBicolor = false,
        bool esOptimizableCorte = false,
        int orden = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        return new FamiliaMaterial
        {
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            Descripcion = descripcion?.Trim(),
            FamiliaPadreId = familiaPadreId,
            TipoComportamiento = tipoComportamiento,
            MaterialDefecto = materialDefecto?.Trim(),
            UnidadDefecto = string.IsNullOrWhiteSpace(unidadDefecto) ? "ud" : unidadDefecto.Trim(),
            UnidadPrecioDefecto = unidadPrecioDefecto,
            PermiteAcabado = permiteAcabado,
            PermiteBicolor = permiteBicolor,
            EsOptimizableCorte = esOptimizableCorte,
            Activa = true,
            Orden = orden
        };
    }

    public void Update(
        string codigo,
        string nombre,
        TipoLineaPedido tipoComportamiento,
        string? descripcion,
        Guid? familiaPadreId,
        string? materialDefecto,
        string unidadDefecto,
        UnidadPrecioPedido unidadPrecioDefecto,
        bool permiteAcabado,
        bool permiteBicolor,
        bool esOptimizableCorte,
        bool activa,
        int orden)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        Codigo = codigo.Trim().ToUpperInvariant();
        Nombre = nombre.Trim();
        Descripcion = descripcion?.Trim();
        FamiliaPadreId = familiaPadreId;
        TipoComportamiento = tipoComportamiento;
        MaterialDefecto = materialDefecto?.Trim();
        UnidadDefecto = string.IsNullOrWhiteSpace(unidadDefecto) ? "ud" : unidadDefecto.Trim();
        UnidadPrecioDefecto = unidadPrecioDefecto;
        PermiteAcabado = permiteAcabado;
        PermiteBicolor = permiteBicolor;
        EsOptimizableCorte = esOptimizableCorte;
        Activa = activa;
        Orden = orden;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Desactivar()
    {
        Activa = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
