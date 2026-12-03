using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Domain.Entities;

namespace TareasObras.Application.Features.ConfiguracionEmpresa;

public record ConfiguracionEmpresaDto(
    Guid? Id,
    string NombreComercial,
    string? RazonSocial,
    string? CifNif,
    string? Direccion,
    string? CodigoPostal,
    string? Poblacion,
    string? Provincia,
    string? DireccionCompleta,
    string? Telefono,
    string? Email,
    string? Web,
    string? DireccionTallerEntrega,
    string? DireccionEntregaDefecto,
    string? NotasPiePedido,
    bool TieneLogo,
    string? LogoDataUrl);

public record GetConfiguracionEmpresaQuery() : IRequest<ConfiguracionEmpresaDto>;

public record UpdateConfiguracionEmpresaCommand(
    string NombreComercial,
    string? RazonSocial,
    string? CifNif,
    string? Direccion,
    string? CodigoPostal,
    string? Poblacion,
    string? Provincia,
    string? Telefono,
    string? Email,
    string? Web,
    string? DireccionTallerEntrega,
    string? NotasPiePedido) : IRequest<ConfiguracionEmpresaDto>;

public record UploadLogoEmpresaCommand(
    Stream FileStream,
    string FileName,
    string MimeType) : IRequest<ConfiguracionEmpresaDto>;

public record DeleteLogoEmpresaCommand() : IRequest<ConfiguracionEmpresaDto>;

internal static class ConfiguracionEmpresaMapper
{
    public static async Task<ConfiguracionEmpresaDto> ToDtoAsync(
        Domain.Entities.ConfiguracionEmpresa? c,
        IFileStorageService storage,
        CancellationToken ct)
    {
        if (c is null)
        {
            return new ConfiguracionEmpresaDto(
                null, string.Empty, null, null, null, null, null, null, null,
                null, null, null, null, null, null, false, null);
        }

        string? logoDataUrl = null;
        if (!string.IsNullOrWhiteSpace(c.LogoUrl))
        {
            await using var stream = await storage.GetFileAsync(c.LogoUrl, ct);
            if (stream is not null)
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms, ct);
                var mime = string.IsNullOrWhiteSpace(c.LogoMimeType) ? "image/png" : c.LogoMimeType;
                logoDataUrl = $"data:{mime};base64,{Convert.ToBase64String(ms.ToArray())}";
            }
        }

        return new ConfiguracionEmpresaDto(
            c.Id,
            c.NombreComercial,
            c.RazonSocial,
            c.CifNif,
            c.Direccion,
            c.CodigoPostal,
            c.Poblacion,
            c.Provincia,
            c.ObtenerDireccionCompleta(),
            c.Telefono,
            c.Email,
            c.Web,
            c.DireccionTallerEntrega,
            c.ObtenerDireccionEntregaDefecto(),
            c.NotasPiePedido,
            !string.IsNullOrWhiteSpace(logoDataUrl),
            logoDataUrl);
    }
}

public class GetConfiguracionEmpresaQueryHandler : IRequestHandler<GetConfiguracionEmpresaQuery, ConfiguracionEmpresaDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;

    public GetConfiguracionEmpresaQueryHandler(IUnitOfWork uow, IFileStorageService storage)
        => (_uow, _storage) = (uow, storage);

    public async Task<ConfiguracionEmpresaDto> Handle(GetConfiguracionEmpresaQuery req, CancellationToken ct)
    {
        var config = await _uow.ConfiguracionEmpresa.GetAsync(ct);
        return await ConfiguracionEmpresaMapper.ToDtoAsync(config, _storage, ct);
    }
}

public class UpdateConfiguracionEmpresaCommandHandler : IRequestHandler<UpdateConfiguracionEmpresaCommand, ConfiguracionEmpresaDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;

    public UpdateConfiguracionEmpresaCommandHandler(IUnitOfWork uow, IFileStorageService storage)
        => (_uow, _storage) = (uow, storage);

    public async Task<ConfiguracionEmpresaDto> Handle(UpdateConfiguracionEmpresaCommand cmd, CancellationToken ct)
    {
        var config = await _uow.ConfiguracionEmpresa.GetAsync(ct);
        if (config is null)
        {
            config = Domain.Entities.ConfiguracionEmpresa.Create(
                cmd.NombreComercial, cmd.RazonSocial, cmd.CifNif,
                cmd.Direccion, cmd.CodigoPostal, cmd.Poblacion, cmd.Provincia,
                cmd.Telefono, cmd.Email, cmd.Web,
                cmd.DireccionTallerEntrega, cmd.NotasPiePedido);
            await _uow.ConfiguracionEmpresa.AddAsync(config, ct);
        }
        else
        {
            config.Update(
                cmd.NombreComercial, cmd.RazonSocial, cmd.CifNif,
                cmd.Direccion, cmd.CodigoPostal, cmd.Poblacion, cmd.Provincia,
                cmd.Telefono, cmd.Email, cmd.Web,
                cmd.DireccionTallerEntrega, cmd.NotasPiePedido);
            _uow.ConfiguracionEmpresa.Update(config);
        }

        await _uow.SaveChangesAsync(ct);
        return await ConfiguracionEmpresaMapper.ToDtoAsync(config, _storage, ct);
    }
}

public class UploadLogoEmpresaCommandHandler : IRequestHandler<UploadLogoEmpresaCommand, ConfiguracionEmpresaDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;

    public UploadLogoEmpresaCommandHandler(IUnitOfWork uow, IFileStorageService storage)
        => (_uow, _storage) = (uow, storage);

    public async Task<ConfiguracionEmpresaDto> Handle(UploadLogoEmpresaCommand cmd, CancellationToken ct)
    {
        var ext = Path.GetExtension(cmd.FileName).ToLowerInvariant();
        var allowed = new[] { ".png", ".jpg", ".jpeg", ".webp", ".svg" };
        if (!allowed.Contains(ext))
            throw new InvalidOperationException("Formato de logo no soportado. Usa PNG, JPG, WEBP o SVG.");

        var mime = ext switch
        {
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        var config = await _uow.ConfiguracionEmpresa.GetAsync(ct);
        if (config is null)
        {
            config = Domain.Entities.ConfiguracionEmpresa.Create();
            await _uow.ConfiguracionEmpresa.AddAsync(config, ct);
        }
        else if (!string.IsNullOrWhiteSpace(config.LogoUrl))
        {
            await _storage.DeleteFileAsync(config.LogoUrl, ct);
        }

        var url = await _storage.SaveFileAsync(cmd.FileStream, cmd.FileName, "empresa", ct);
        config.SetLogo(url, mime);
        await _uow.SaveChangesAsync(ct);

        return await ConfiguracionEmpresaMapper.ToDtoAsync(config, _storage, ct);
    }
}

public class DeleteLogoEmpresaCommandHandler : IRequestHandler<DeleteLogoEmpresaCommand, ConfiguracionEmpresaDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;

    public DeleteLogoEmpresaCommandHandler(IUnitOfWork uow, IFileStorageService storage)
        => (_uow, _storage) = (uow, storage);

    public async Task<ConfiguracionEmpresaDto> Handle(DeleteLogoEmpresaCommand cmd, CancellationToken ct)
    {
        var config = await _uow.ConfiguracionEmpresa.GetAsync(ct);
        if (config is not null)
        {
            if (!string.IsNullOrWhiteSpace(config.LogoUrl))
                await _storage.DeleteFileAsync(config.LogoUrl, ct);

            config.SetLogo(null, null);
            _uow.ConfiguracionEmpresa.Update(config);
            await _uow.SaveChangesAsync(ct);
        }

        return await ConfiguracionEmpresaMapper.ToDtoAsync(config, _storage, ct);
    }
}
