using TareasObras.Domain.Common;

namespace TareasObras.Domain.Entities;

public class ConfiguracionEmpresa : BaseEntity
{
    public string NombreComercial { get; private set; } = string.Empty;
    public string? RazonSocial { get; private set; }
    public string? CifNif { get; private set; }
    public string? Direccion { get; private set; }
    public string? CodigoPostal { get; private set; }
    public string? Poblacion { get; private set; }
    public string? Provincia { get; private set; }
    public string? Telefono { get; private set; }
    public string? Email { get; private set; }
    public string? Web { get; private set; }
    public string? DireccionTallerEntrega { get; private set; }
    public string? NotasPiePedido { get; private set; }
    public string? LogoUrl { get; private set; }
    public string? LogoMimeType { get; private set; }

    private ConfiguracionEmpresa() { }

    public static ConfiguracionEmpresa Create(
        string? nombreComercial = null,
        string? razonSocial = null,
        string? cifNif = null,
        string? direccion = null,
        string? codigoPostal = null,
        string? poblacion = null,
        string? provincia = null,
        string? telefono = null,
        string? email = null,
        string? web = null,
        string? direccionTallerEntrega = null,
        string? notasPiePedido = null)
    {
        return new ConfiguracionEmpresa
        {
            NombreComercial = nombreComercial?.Trim() ?? string.Empty,
            RazonSocial = razonSocial?.Trim(),
            CifNif = cifNif?.Trim().ToUpperInvariant(),
            Direccion = direccion?.Trim(),
            CodigoPostal = codigoPostal?.Trim(),
            Poblacion = poblacion?.Trim(),
            Provincia = provincia?.Trim(),
            Telefono = telefono?.Trim(),
            Email = email?.Trim(),
            Web = web?.Trim(),
            DireccionTallerEntrega = direccionTallerEntrega?.Trim(),
            NotasPiePedido = notasPiePedido?.Trim(),
        };
    }

    public void Update(
        string? nombreComercial,
        string? razonSocial,
        string? cifNif,
        string? direccion,
        string? codigoPostal,
        string? poblacion,
        string? provincia,
        string? telefono,
        string? email,
        string? web,
        string? direccionTallerEntrega,
        string? notasPiePedido)
    {
        NombreComercial = nombreComercial?.Trim() ?? string.Empty;
        RazonSocial = razonSocial?.Trim();
        CifNif = cifNif?.Trim().ToUpperInvariant();
        Direccion = direccion?.Trim();
        CodigoPostal = codigoPostal?.Trim();
        Poblacion = poblacion?.Trim();
        Provincia = provincia?.Trim();
        Telefono = telefono?.Trim();
        Email = email?.Trim();
        Web = web?.Trim();
        DireccionTallerEntrega = direccionTallerEntrega?.Trim();
        NotasPiePedido = notasPiePedido?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetLogo(string? logoUrl, string? mimeType)
    {
        LogoUrl = logoUrl?.Trim();
        LogoMimeType = mimeType?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public string? ObtenerDireccionCompleta()
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(Direccion)) partes.Add(Direccion.Trim());

        var localidad = string.Join(" ", new[] { CodigoPostal?.Trim(), Poblacion?.Trim() }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (!string.IsNullOrWhiteSpace(localidad)) partes.Add(localidad);

        if (!string.IsNullOrWhiteSpace(Provincia) &&
            !string.Equals(Provincia.Trim(), Poblacion?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            partes.Add(Provincia.Trim());
        }

        return partes.Count > 0 ? string.Join(", ", partes) : null;
    }

    public string? ObtenerDireccionEntregaDefecto()
        => !string.IsNullOrWhiteSpace(DireccionTallerEntrega)
            ? DireccionTallerEntrega.Trim()
            : ObtenerDireccionCompleta();
}
