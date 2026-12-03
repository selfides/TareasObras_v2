using MediatR;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Application.Features.Pedidos.DTOs;
using TareasObras.Application.Features.Pedidos.Queries;
using TareasObras.Domain.Entities;
using TareasObras.Domain.Enums;

namespace TareasObras.Application.Features.Pedidos.Commands;

public record RegistrarRecepcionPedidoCommand(
    Guid PedidoId,
    RegistrarRecepcionRequest Request) : IRequest<RecepcionResultadoDto>;

public class RegistrarRecepcionPedidoCommandHandler : IRequestHandler<RegistrarRecepcionPedidoCommand, RecepcionResultadoDto>
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public RegistrarRecepcionPedidoCommandHandler(IUnitOfWork uow, ICurrentUserService currentUser)
        => (_uow, _currentUser) = (uow, currentUser);

    public async Task<RecepcionResultadoDto> Handle(RegistrarRecepcionPedidoCommand cmd, CancellationToken ct)
    {
        if (string.Equals(_currentUser.Role, "Operario", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Solo Admin o Supervisor pueden registrar recepciones de pedidos.");

        var pedido = await _uow.Pedidos.GetByIdWithDetailsAsync(cmd.PedidoId, ct)
            ?? throw new KeyNotFoundException("Pedido no encontrado.");

        if (pedido.Estado is not (EstadoPedido.Enviado or EstadoPedido.RecibidoParcial))
            throw new InvalidOperationException($"Solo se puede recepcionar un pedido en estado Enviado o Recibido parcial (estado actual: {pedido.Estado}).");

        var lineasReq = cmd.Request.Lineas?.Where(x => x.CantidadRecibidaAhora > 0).ToList() ?? new();
        if (lineasReq.Count == 0)
            throw new InvalidOperationException("Debes indicar al menos una cantidad recibida mayor que 0.");

        var fechaRecepcion = cmd.Request.FechaRecepcion?.Date ?? DateTime.UtcNow.Date;
        var fechaRecepcionUtc = DateTime.SpecifyKind(fechaRecepcion, DateTimeKind.Utc);

        Obra? obra = null;
        if (cmd.Request.ImputarMaterialObra && pedido.ObraId.HasValue)
        {
            obra = await _uow.Obras.GetByIdAsync(pedido.ObraId.Value, ct);
        }

        int lineasActualizadas = 0;
        int materialesImputados = 0;
        decimal importeImputadoTotal = 0m;

        foreach (var item in lineasReq)
        {
            var linea = pedido.Lineas.FirstOrDefault(l => !l.IsDeleted && l.Id == item.LineaPedidoId);
            if (linea is null) continue;

            linea.RegistrarRecepcion(item.CantidadRecibidaAhora);
            lineasActualizadas++;

            if (cmd.Request.ImputarMaterialObra && obra is not null)
            {
                var precioUnitario = item.PrecioUnitarioReal ?? linea.PrecioUnitario ?? 0m;
                if (linea.UnidadPrecio == UnidadPrecioPedido.PorKg
                    && !linea.PesoUnitarioKg.HasValue
                    && !linea.PesoTotalKg.HasValue
                    && precioUnitario > 0m)
                {
                    throw new InvalidOperationException(
                        $"La línea '{linea.Descripcion}' se factura por kg pero no tiene peso definido. Indica el peso en la línea o desmarca la imputación automática.");
                }
                var (cantidadFacturable, unidadFacturable) = CalcularCantidadFacturable(linea, item.CantidadRecibidaAhora);

                var descParts = new List<string> { linea.Descripcion };
                if (!string.IsNullOrWhiteSpace(linea.Referencia))
                    descParts.Insert(0, $"[{linea.Referencia}]");
                if (linea.Tipo == TipoLineaPedido.Barra && linea.LargoMm.HasValue)
                    descParts.Add($"L={linea.LargoMm:0.##}mm");
                else if ((linea.Tipo == TipoLineaPedido.Vidrio || linea.Tipo == TipoLineaPedido.Chapa) && linea.AnchoMm.HasValue && linea.AltoMm.HasValue)
                    descParts.Add($"{linea.AnchoMm:0.##}x{linea.AltoMm:0.##}mm");
                if (!string.IsNullOrWhiteSpace(linea.AcabadoTexto))
                    descParts.Add(string.IsNullOrWhiteSpace(linea.AcabadoInteriorTexto)
                        ? linea.AcabadoTexto
                        : $"Ext:{linea.AcabadoTexto} / Int:{linea.AcabadoInteriorTexto}");

                var descFinal = string.Join(" ", descParts);
                if (descFinal.Length > 280) descFinal = descFinal[..280];

                var obs = string.IsNullOrWhiteSpace(cmd.Request.Observaciones)
                    ? $"Recepción de pedido {pedido.Numero}"
                    : $"Pedido {pedido.Numero} - {cmd.Request.Observaciones.Trim()}";

                var material = MaterialObra.Create(
                    obraId: obra.Id,
                    descripcion: descFinal,
                    unidad: unidadFacturable,
                    cantidad: cantidadFacturable,
                    precioUnitario: precioUnitario,
                    fecha: fechaRecepcionUtc,
                    proveedorId: pedido.ProveedorId,
                    numeroAlbaran: cmd.Request.NumeroAlbaran,
                    numeroFactura: null,
                    observaciones: obs,
                    lineaPartidaId: linea.LineaPartidaId,
                    lineaPedidoId: linea.Id);

                await _uow.MaterialesObra.AddAsync(material, ct);
                importeImputadoTotal += material.ImporteReal;
                materialesImputados++;
            }
        }

        if (obra is not null && importeImputadoTotal > 0m)
        {
            obra.ActualizarPresupuestoReal(importeImputadoTotal);
            _uow.Obras.Update(obra);
        }

        pedido.MarcarRecepcion(fechaRecepcionUtc);
        _uow.Pedidos.Update(pedido);
        await _uow.SaveChangesAsync(ct);

        var reloaded = await _uow.Pedidos.GetByIdWithDetailsAsync(pedido.Id, ct) ?? pedido;
        return new RecepcionResultadoDto(
            PedidoMapper.ToDetailDto(reloaded, _currentUser),
            lineasActualizadas,
            materialesImputados);
    }

    private static (decimal Cantidad, string Unidad) CalcularCantidadFacturable(LineaPedido linea, decimal cantidadRecibida)
    {
        return linea.UnidadPrecio switch
        {
            UnidadPrecioPedido.PorMetroLineal when linea.LargoMm.HasValue =>
                (Math.Round(cantidadRecibida * (linea.LargoMm.Value / 1000m), 3), "ml"),
            UnidadPrecioPedido.PorMetroCuadrado when linea.MetrosCuadradosUnitarios.HasValue =>
                (Math.Round(cantidadRecibida * linea.MetrosCuadradosUnitarios.Value, 3), "m²"),
            UnidadPrecioPedido.PorKg when linea.PesoUnitarioKg.HasValue =>
                (Math.Round(cantidadRecibida * linea.PesoUnitarioKg.Value, 3), "kg"),
            UnidadPrecioPedido.PorKg when linea.PesoTotalKg.HasValue && linea.Cantidad > 0 =>
                (Math.Round(cantidadRecibida * (linea.PesoTotalKg.Value / linea.Cantidad), 3), "kg"),
            _ => (cantidadRecibida, linea.Unidad)
        };
    }
}
