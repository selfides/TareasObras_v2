using TareasObras.Domain.Common;
using TareasObras.Domain.Enums;

namespace TareasObras.Domain.Entities;

public class Acabado : BaseEntity
{
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public GrupoAcabado Grupo { get; private set; } = GrupoAcabado.Lacado;
    public string? ColorHex { get; private set; }
    public decimal? IncrementoPorcentaje { get; private set; }
    public bool Activo { get; private set; } = true;

    private Acabado() { }

    public static Acabado Create(
        string codigo,
        string nombre,
        GrupoAcabado grupo,
        string? colorHex = null,
        decimal? incrementoPorcentaje = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        return new Acabado
        {
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            Grupo = grupo,
            ColorHex = colorHex?.Trim(),
            IncrementoPorcentaje = incrementoPorcentaje,
            Activo = true
        };
    }

    public void Update(
        string codigo,
        string nombre,
        GrupoAcabado grupo,
        string? colorHex,
        decimal? incrementoPorcentaje,
        bool activo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        Codigo = codigo.Trim().ToUpperInvariant();
        Nombre = nombre.Trim();
        Grupo = grupo;
        ColorHex = colorHex?.Trim();
        IncrementoPorcentaje = incrementoPorcentaje;
        Activo = activo;
        UpdatedAt = DateTime.UtcNow;
    }
}
