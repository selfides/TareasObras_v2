using Microsoft.EntityFrameworkCore;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Domain.Entities;

namespace TareasObras.Infrastructure.Persistence.Repositories;

public class ObraRepository : IObraRepository
{
    private readonly AppDbContext _ctx;
    public ObraRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Obra?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Obras.Include(o => o.Tareas).FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<Obra?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Obras.IgnoreQueryFilters().Include(o => o.Tareas).FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<Obra?> GetByCodigoAsync(string codigo, CancellationToken ct = default)
        => await _ctx.Obras.FirstOrDefaultAsync(o => o.Codigo == codigo.Trim().ToUpper(), ct);

    public async Task<IEnumerable<Obra>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.Obras.Include(o => o.Tareas).OrderBy(o => o.Codigo).ToListAsync(ct);

    public async Task<IEnumerable<Obra>> GetFilteredAsync(string? search, string? estado, CancellationToken ct = default)
    {
        var query = _ctx.Obras.Include(o => o.Tareas).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(o => o.Nombre.Contains(search) || o.Codigo.Contains(search) || (o.Cliente != null && o.Cliente.Contains(search)));
        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<Domain.Enums.EstadoObra>(estado, out var estadoEnum))
            query = query.Where(o => o.Estado == estadoEnum);
        return await query.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
    }

    public async Task<Dictionary<Guid, decimal>> GetCostesRealesAsync(CancellationToken ct = default)
    {
        var horas = await _ctx.RegistrosHoras
            .GroupBy(r => r.ObraId)
            .Select(g => new { ObraId = g.Key, Total = g.Sum(r => (decimal?)(r.Horas * r.CosteHoraAplicado)) ?? 0m })
            .ToDictionaryAsync(x => x.ObraId, x => x.Total, ct);

        var materiales = await _ctx.MaterialesObra
            .GroupBy(m => m.ObraId)
            .Select(g => new { ObraId = g.Key, Total = g.Sum(m => (decimal?)(m.Cantidad * m.PrecioUnitario)) ?? 0m })
            .ToDictionaryAsync(x => x.ObraId, x => x.Total, ct);

        var allObraIds = horas.Keys.Union(materiales.Keys).Distinct();
        var result = new Dictionary<Guid, decimal>();
        foreach (var id in allObraIds)
        {
            result[id] = horas.GetValueOrDefault(id) + materiales.GetValueOrDefault(id);
        }
        return result;
    }

    public async Task<decimal> GetCosteRealAsync(Guid obraId, CancellationToken ct = default)
    {
        var totalHoras = await _ctx.RegistrosHoras
            .Where(r => r.ObraId == obraId)
            .SumAsync(r => (decimal?)(r.Horas * r.CosteHoraAplicado), ct) ?? 0m;

        var totalMateriales = await _ctx.MaterialesObra
            .Where(m => m.ObraId == obraId)
            .SumAsync(m => (decimal?)(m.Cantidad * m.PrecioUnitario), ct) ?? 0m;

        return totalHoras + totalMateriales;
    }

    public async Task AddAsync(Obra obra, CancellationToken ct = default) => await _ctx.Obras.AddAsync(obra, ct);
    public void Update(Obra obra) => _ctx.Obras.Update(obra);
    public void Delete(Obra obra) => _ctx.Obras.Remove(obra);
}

public class TareaRepository : ITareaRepository
{
    private readonly AppDbContext _ctx;
    public TareaRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Tarea?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Tareas.Include(t => t.Cuadrilla).FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IEnumerable<Tarea>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.Tareas.Include(t => t.Cuadrilla).Include(t => t.Obra)
            .OrderBy(t => t.Prioridad).ThenBy(t => t.FechaLimite).ToListAsync(ct);

    public async Task<IEnumerable<Tarea>> GetByObraIdAsync(Guid obraId, CancellationToken ct = default)
        => await _ctx.Tareas.Include(t => t.Cuadrilla).Include(t => t.LineaPartida).Where(t => t.ObraId == obraId)
            .OrderBy(t => t.Prioridad).ThenBy(t => t.FechaLimite).ToListAsync(ct);

    public async Task<IEnumerable<Tarea>> GetByUsuarioIdAsync(string usuarioId, CancellationToken ct = default)
        => await _ctx.Tareas.Include(t => t.Obra)
            .Where(t => t.UsuarioAsignadoId.HasValue && t.UsuarioAsignadoId.ToString() == usuarioId)
            .OrderByDescending(t => t.Prioridad).ToListAsync(ct);

    public async Task<IEnumerable<Tarea>> GetByFechaAsync(DateTime fecha, CancellationToken ct = default)
        => await _ctx.Tareas.Include(t => t.Cuadrilla).Include(t => t.Obra)
            .Where(t => t.CreatedAt.Date == fecha.Date)
            .OrderBy(t => t.Prioridad).ThenBy(t => t.FechaLimite).ToListAsync(ct);

    public async Task AddAsync(Tarea tarea, CancellationToken ct = default) => await _ctx.Tareas.AddAsync(tarea, ct);
    public void Update(Tarea tarea) => _ctx.Tareas.Update(tarea);
    public void Delete(Tarea tarea) => _ctx.Tareas.Remove(tarea);
}

public class CuadrillaRepository : ICuadrillaRepository
{
    private readonly AppDbContext _ctx;
    public CuadrillaRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Cuadrilla?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Cuadrillas.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IEnumerable<Cuadrilla>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.Cuadrillas.OrderBy(c => c.Nombre).ToListAsync(ct);

    public async Task AddAsync(Cuadrilla cuadrilla, CancellationToken ct = default) => await _ctx.Cuadrillas.AddAsync(cuadrilla, ct);
    public void Update(Cuadrilla cuadrilla) => _ctx.Cuadrillas.Update(cuadrilla);
}

public class CategoriaOperarioRepository : ICategoriaOperarioRepository
{
    private readonly AppDbContext _ctx;
    public CategoriaOperarioRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<CategoriaOperario?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.CategoriasOperario.Include(c => c.Operarios).FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IEnumerable<CategoriaOperario>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.CategoriasOperario.Include(c => c.Operarios).OrderBy(c => c.Nombre).ToListAsync(ct);

    public async Task AddAsync(CategoriaOperario cat, CancellationToken ct = default) => await _ctx.CategoriasOperario.AddAsync(cat, ct);
    public void Update(CategoriaOperario cat) => _ctx.CategoriasOperario.Update(cat);
    public void Delete(CategoriaOperario cat) => _ctx.CategoriasOperario.Remove(cat);
}

public class OperarioRepository : IOperarioRepository
{
    private readonly AppDbContext _ctx;
    public OperarioRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Operario?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Operarios.Include(o => o.Categoria).Include(o => o.Cuadrilla).FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<Operario?> GetByUserIdAsync(string userId, CancellationToken ct = default)
        => await _ctx.Operarios.Include(o => o.Categoria).Include(o => o.Cuadrilla).FirstOrDefaultAsync(o => o.UserId == userId, ct);

    public async Task<IEnumerable<Operario>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.Operarios.OrderBy(o => o.Apellidos).ToListAsync(ct);

    public async Task<IEnumerable<Operario>> GetAllWithDetailsAsync(CancellationToken ct = default)
        => await _ctx.Operarios.Include(o => o.Categoria).Include(o => o.Cuadrilla).OrderBy(o => o.Apellidos).ToListAsync(ct);

    public async Task AddAsync(Operario op, CancellationToken ct = default) => await _ctx.Operarios.AddAsync(op, ct);
    public void Update(Operario op) => _ctx.Operarios.Update(op);
    public void Delete(Operario op) => _ctx.Operarios.Remove(op);
}

public class RegistroHorasRepository : IRegistroHorasRepository
{
    private readonly AppDbContext _ctx;
    public RegistroHorasRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Domain.Entities.RegistroHoras?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.RegistrosHoras.Include(r => r.Operario).Include(r => r.Categoria).Include(r => r.Tarea).FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IEnumerable<Domain.Entities.RegistroHoras>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.RegistrosHoras.Include(r => r.Operario).Include(r => r.Categoria).Include(r => r.Obra).Include(r => r.Tarea)
            .OrderByDescending(r => r.Fecha).ToListAsync(ct);

    public async Task<IEnumerable<Domain.Entities.RegistroHoras>> GetByObraIdAsync(Guid obraId, CancellationToken ct = default)
        => await _ctx.RegistrosHoras.Include(r => r.Operario).Include(r => r.Categoria).Include(r => r.Tarea)
            .Where(r => r.ObraId == obraId).OrderByDescending(r => r.Fecha).ToListAsync(ct);

    public async Task<IEnumerable<Domain.Entities.RegistroHoras>> GetByFechaAsync(DateTime fecha, CancellationToken ct = default)
    {
        var inicio = DateTime.SpecifyKind(fecha.Date, DateTimeKind.Utc);
        var fin = inicio.AddDays(1);
        return await _ctx.RegistrosHoras.Include(r => r.Operario).Include(r => r.Categoria).Include(r => r.Obra).Include(r => r.Tarea)
            .Where(r => r.Fecha >= inicio && r.Fecha < fin).OrderByDescending(r => r.Fecha).ToListAsync(ct);
    }

    public async Task<Domain.Entities.RegistroHoras?> GetFichajeActivoAsync(Guid operarioId, CancellationToken ct = default)
        => await _ctx.RegistrosHoras
            .Include(r => r.Obra)
            .Include(r => r.Tarea)
            .Include(r => r.Categoria)
            .FirstOrDefaultAsync(r => r.OperarioId == operarioId && r.EnCurso, ct);

    public async Task<IEnumerable<Domain.Entities.RegistroHoras>> GetByOperarioAsync(Guid operarioId, DateTime? desde = null, DateTime? hasta = null, CancellationToken ct = default)
    {
        var query = _ctx.RegistrosHoras
            .Include(r => r.Obra)
            .Include(r => r.Tarea)
            .Include(r => r.Categoria)
            .Where(r => r.OperarioId == operarioId);

        if (desde.HasValue)
        {
            var desdeUtc = DateTime.SpecifyKind(desde.Value.Date, DateTimeKind.Utc);
            query = query.Where(r => r.Fecha >= desdeUtc);
        }

        if (hasta.HasValue)
        {
            var hastaExclusivoUtc = DateTime.SpecifyKind(hasta.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(r => r.Fecha < hastaExclusivoUtc);
        }

        return await query.OrderByDescending(r => r.Fecha).ThenByDescending(r => r.HoraInicio).ToListAsync(ct);
    }

    public async Task AddAsync(Domain.Entities.RegistroHoras reg, CancellationToken ct = default) => await _ctx.RegistrosHoras.AddAsync(reg, ct);
    public void Update(Domain.Entities.RegistroHoras reg) => _ctx.RegistrosHoras.Update(reg);
    public void Delete(Domain.Entities.RegistroHoras reg) => _ctx.RegistrosHoras.Remove(reg);
}


public class PresupuestoRepository : IPresupuestoRepository
{
    private readonly AppDbContext _ctx;
    public PresupuestoRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Presupuesto?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Presupuestos.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Presupuesto?> GetByIdWithLinesAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Presupuestos
            .Include(p => p.LineasMaterial)
            .Include(p => p.LineasHoras).ThenInclude(l => l.Categoria)
            .Include(p => p.Partidas).ThenInclude(p => p.Lineas)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IEnumerable<Presupuesto>> GetByObraIdAsync(Guid obraId, CancellationToken ct = default)
        => await _ctx.Presupuestos
            .Include(p => p.LineasMaterial)
            .Include(p => p.LineasHoras).ThenInclude(l => l.Categoria)
            .Include(p => p.Partidas).ThenInclude(p => p.Lineas)
            .Where(p => p.ObraId == obraId).OrderByDescending(p => p.Version).ToListAsync(ct);

    public async Task<int> GetNextVersionAsync(Guid obraId, CancellationToken ct = default)
    {
        // Incluye eliminados: el índice único (ObraId, Version) también los cuenta.
        var max = await _ctx.Presupuestos.IgnoreQueryFilters().Where(p => p.ObraId == obraId).MaxAsync(p => (int?)p.Version, ct);
        return (max ?? 0) + 1;
    }

    public async Task AddAsync(Presupuesto p, CancellationToken ct = default) => await _ctx.Presupuestos.AddAsync(p, ct);
    public void Update(Presupuesto p) => _ctx.Presupuestos.Update(p);
    public void Delete(Presupuesto p) => _ctx.Presupuestos.Remove(p);
}

public class LineaPresupuestoMaterialRepository : ILineaPresupuestoMaterialRepository
{
    private readonly AppDbContext _ctx;
    public LineaPresupuestoMaterialRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task AddAsync(LineaPresupuestoMaterial l, CancellationToken ct = default) => await _ctx.LineasPresupuestoMaterial.AddAsync(l, ct);
    public void Delete(LineaPresupuestoMaterial l) => _ctx.LineasPresupuestoMaterial.Remove(l);
}

public class LineaPresupuestoHorasRepository : ILineaPresupuestoHorasRepository
{
    private readonly AppDbContext _ctx;
    public LineaPresupuestoHorasRepository(AppDbContext ctx) => _ctx = ctx;
    public async Task AddAsync(LineaPresupuestoHoras l, CancellationToken ct = default) => await _ctx.LineasPresupuestoHoras.AddAsync(l, ct);
    public void Delete(LineaPresupuestoHoras l) => _ctx.LineasPresupuestoHoras.Remove(l);
}

public class MaterialObraRepository : IMaterialObraRepository
{
    private readonly AppDbContext _ctx;
    public MaterialObraRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<MaterialObra?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.MaterialesObra.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IEnumerable<MaterialObra>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.MaterialesObra.Include(m => m.Obra).Include(m => m.LineaPartida)
            .OrderByDescending(m => m.Fecha).ToListAsync(ct);

    public async Task<IEnumerable<MaterialObra>> GetByObraIdAsync(Guid obraId, CancellationToken ct = default)
        => await _ctx.MaterialesObra.Include(m => m.LineaPartida).Where(m => m.ObraId == obraId).OrderByDescending(m => m.Fecha).ToListAsync(ct);

    public async Task<IEnumerable<MaterialObra>> GetByFechaAsync(DateTime fecha, CancellationToken ct = default)
        => await _ctx.MaterialesObra.Include(m => m.Obra).Include(m => m.LineaPartida)
            .Where(m => m.Fecha.Date == fecha.Date)
            .OrderByDescending(m => m.Fecha).ToListAsync(ct);

    public async Task<MaterialObra?> GetByHashAsync(string hash, CancellationToken ct = default)
        => await _ctx.MaterialesObra.Include(m => m.Obra).Include(m => m.LineaPartida)
            .FirstOrDefaultAsync(m => m.DocumentoHash == hash, ct);

    public async Task AddAsync(MaterialObra m, CancellationToken ct = default) => await _ctx.MaterialesObra.AddAsync(m, ct);
    public void Update(MaterialObra m) => _ctx.MaterialesObra.Update(m);
    public void Delete(MaterialObra m) => _ctx.MaterialesObra.Remove(m);
}

public class PartidaPresupuestoRepository : IPartidaPresupuestoRepository
{
    private readonly AppDbContext _ctx;
    public PartidaPresupuestoRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<PartidaPresupuesto?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.PartidasPresupuesto.Include(p => p.Lineas).ThenInclude(l => l.CategoriaOperario)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IEnumerable<PartidaPresupuesto>> GetByPresupuestoIdAsync(Guid presupuestoId, CancellationToken ct = default)
        => await _ctx.PartidasPresupuesto.Include(p => p.Lineas).ThenInclude(l => l.CategoriaOperario)
            .Where(p => p.PresupuestoId == presupuestoId).OrderBy(p => p.Orden).ToListAsync(ct);

    public async Task AddAsync(PartidaPresupuesto p, CancellationToken ct = default) => await _ctx.PartidasPresupuesto.AddAsync(p, ct);
    public void Update(PartidaPresupuesto p) => _ctx.PartidasPresupuesto.Update(p);
    public void Delete(PartidaPresupuesto p) => _ctx.PartidasPresupuesto.Remove(p);
}

public class LineaPartidaRepository : ILineaPartidaRepository
{
    private readonly AppDbContext _ctx;
    public LineaPartidaRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<LineaPartida?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.LineasPartida.FirstOrDefaultAsync(l => l.Id == id, ct);

    public async Task AddAsync(LineaPartida l, CancellationToken ct = default) => await _ctx.LineasPartida.AddAsync(l, ct);
    public void Update(LineaPartida l) => _ctx.LineasPartida.Update(l);
    public void Delete(LineaPartida l) => _ctx.LineasPartida.Remove(l);
}

public class ProveedorRepository : IProveedorRepository
{
    private readonly AppDbContext _ctx;
    public ProveedorRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Proveedor?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Proveedores.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IEnumerable<Proveedor>> GetAllAsync(CancellationToken ct = default)
        => await _ctx.Proveedores.OrderBy(p => p.Nombre).ToListAsync(ct);

    public async Task AddAsync(Proveedor p, CancellationToken ct = default) => await _ctx.Proveedores.AddAsync(p, ct);
    public void Update(Proveedor p) => _ctx.Proveedores.Update(p);
    public void Delete(Proveedor p) => _ctx.Proveedores.Remove(p);
}

public class TicketPendienteRepository : ITicketPendienteRepository
{
    private readonly AppDbContext _ctx;
    public TicketPendienteRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<TicketPendiente?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.TicketsPendientes.Include(t => t.Obra).FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<TicketPendiente?> GetByHashAsync(string hash, CancellationToken ct = default)
        => await _ctx.TicketsPendientes.FirstOrDefaultAsync(t => t.DocumentoHash == hash, ct);

    public async Task<IEnumerable<TicketPendiente>> GetAllAsync(
        Domain.Enums.EstadoTicketPendiente? estado = null,
        Guid? obraId = null,
        string? usuarioId = null,
        CancellationToken ct = default)
    {
        var query = _ctx.TicketsPendientes.Include(t => t.Obra).AsQueryable();

        if (estado.HasValue)
            query = query.Where(t => t.Estado == estado.Value);

        if (obraId.HasValue && obraId.Value != Guid.Empty)
            query = query.Where(t => t.ObraId == obraId.Value);

        if (!string.IsNullOrWhiteSpace(usuarioId))
            query = query.Where(t => t.UsuarioId == usuarioId);

        return await query.OrderByDescending(t => t.CreatedAt).ToListAsync(ct);
    }

    public async Task AddAsync(TicketPendiente ticket, CancellationToken ct = default)
        => await _ctx.TicketsPendientes.AddAsync(ticket, ct);

    public void Update(TicketPendiente ticket) => _ctx.TicketsPendientes.Update(ticket);
    public void Delete(TicketPendiente ticket) => _ctx.TicketsPendientes.Remove(ticket);
}

public class FamiliaMaterialRepository : IFamiliaMaterialRepository
{
    private readonly AppDbContext _ctx;
    public FamiliaMaterialRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<FamiliaMaterial?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.FamiliasMaterial.Include(f => f.FamiliaPadre).FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<FamiliaMaterial?> GetByCodigoAsync(string codigo, CancellationToken ct = default)
        => await _ctx.FamiliasMaterial.FirstOrDefaultAsync(f => f.Codigo == codigo.Trim().ToUpperInvariant(), ct);

    public async Task<IEnumerable<FamiliaMaterial>> GetAllAsync(bool soloActivas = false, CancellationToken ct = default)
    {
        var q = _ctx.FamiliasMaterial.Include(f => f.FamiliaPadre).AsQueryable();
        if (soloActivas) q = q.Where(f => f.Activa);
        return await q.OrderBy(f => f.Orden).ThenBy(f => f.Nombre).ToListAsync(ct);
    }

    public async Task AddAsync(FamiliaMaterial familia, CancellationToken ct = default) => await _ctx.FamiliasMaterial.AddAsync(familia, ct);
    public void Update(FamiliaMaterial familia) => _ctx.FamiliasMaterial.Update(familia);
    public void Delete(FamiliaMaterial familia) => _ctx.FamiliasMaterial.Remove(familia);
}

public class AcabadoRepository : IAcabadoRepository
{
    private readonly AppDbContext _ctx;
    public AcabadoRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Acabado?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Acabados.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<Acabado?> GetByCodigoAsync(string codigo, CancellationToken ct = default)
        => await _ctx.Acabados.FirstOrDefaultAsync(a => a.Codigo == codigo.Trim().ToUpperInvariant(), ct);

    public async Task<IEnumerable<Acabado>> GetAllAsync(bool soloActivos = false, CancellationToken ct = default)
    {
        var q = _ctx.Acabados.AsQueryable();
        if (soloActivos) q = q.Where(a => a.Activo);
        return await q.OrderBy(a => a.Grupo).ThenBy(a => a.Nombre).ToListAsync(ct);
    }

    public async Task AddAsync(Acabado acabado, CancellationToken ct = default) => await _ctx.Acabados.AddAsync(acabado, ct);
    public void Update(Acabado acabado) => _ctx.Acabados.Update(acabado);
    public void Delete(Acabado acabado) => _ctx.Acabados.Remove(acabado);
}

public class ArticuloCatalogoRepository : IArticuloCatalogoRepository
{
    private readonly AppDbContext _ctx;
    public ArticuloCatalogoRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<ArticuloCatalogo?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.ArticulosCatalogo
            .Include(a => a.FamiliaMaterial)
            .Include(a => a.ProveedorHabitual)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IEnumerable<ArticuloCatalogo>> GetFilteredAsync(Guid? familiaId = null, string? search = null, bool soloActivos = true, CancellationToken ct = default)
    {
        var q = _ctx.ArticulosCatalogo
            .Include(a => a.FamiliaMaterial)
            .Include(a => a.ProveedorHabitual)
            .AsQueryable();

        if (soloActivos) q = q.Where(a => a.Activo);
        if (familiaId.HasValue && familiaId.Value != Guid.Empty) q = q.Where(a => a.FamiliaMaterialId == familiaId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(a => a.Referencia.ToLower().Contains(term) || a.Descripcion.ToLower().Contains(term));
        }

        return await q.OrderBy(a => a.Referencia).Take(200).ToListAsync(ct);
    }

    public async Task AddAsync(ArticuloCatalogo articulo, CancellationToken ct = default) => await _ctx.ArticulosCatalogo.AddAsync(articulo, ct);
    public void Update(ArticuloCatalogo articulo) => _ctx.ArticulosCatalogo.Update(articulo);
    public void Delete(ArticuloCatalogo articulo) => _ctx.ArticulosCatalogo.Remove(articulo);
}

public class PedidoRepository : IPedidoRepository
{
    private readonly AppDbContext _ctx;
    public PedidoRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<Pedido?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Pedidos
            .Include(p => p.Obra)
            .Include(p => p.Proveedor)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Pedido?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
        => await _ctx.Pedidos
            .Include(p => p.Obra)
            .Include(p => p.Proveedor)
            .Include(p => p.Lineas)
                .ThenInclude(l => l.FamiliaMaterial)
            .Include(p => p.Lineas)
                .ThenInclude(l => l.Acabado)
            .Include(p => p.Lineas)
                .ThenInclude(l => l.AcabadoInterior)
            .Include(p => p.Lineas)
                .ThenInclude(l => l.Adjuntos)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IEnumerable<Pedido>> GetFilteredAsync(
        Guid? obraId = null,
        bool soloStock = false,
        Guid? proveedorId = null,
        Domain.Enums.EstadoPedido? estado = null,
        string? search = null,
        string? createdBy = null,
        CancellationToken ct = default)
    {
        var q = _ctx.Pedidos
            .Include(p => p.Obra)
            .Include(p => p.Proveedor)
            .Include(p => p.Lineas.Where(l => !l.IsDeleted))
            .AsQueryable();

        if (soloStock)
            q = q.Where(p => p.ObraId == null);
        else if (obraId.HasValue && obraId.Value != Guid.Empty)
            q = q.Where(p => p.ObraId == obraId.Value);

        if (proveedorId.HasValue && proveedorId.Value != Guid.Empty)
            q = q.Where(p => p.ProveedorId == proveedorId.Value);

        if (estado.HasValue)
            q = q.Where(p => p.Estado == estado.Value);

        if (!string.IsNullOrWhiteSpace(createdBy))
            q = q.Where(p => p.CreatedBy == createdBy);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(p =>
                p.Numero.ToLower().Contains(term) ||
                (p.ReferenciaProveedor != null && p.ReferenciaProveedor.ToLower().Contains(term)) ||
                (p.Observaciones != null && p.Observaciones.ToLower().Contains(term)) ||
                (p.Obra != null && (p.Obra.Codigo.ToLower().Contains(term) || p.Obra.Nombre.ToLower().Contains(term))) ||
                (p.Proveedor != null && p.Proveedor.Nombre.ToLower().Contains(term)) ||
                p.Lineas.Any(l => !l.IsDeleted && (l.Descripcion.ToLower().Contains(term) || (l.Referencia != null && l.Referencia.ToLower().Contains(term)))));
        }

        return await q.OrderByDescending(p => p.FechaPedido).ThenByDescending(p => p.CreatedAt).ToListAsync(ct);
    }

    public async Task<LineaPedido?> GetLineaByIdAsync(Guid lineaId, CancellationToken ct = default)
        => await _ctx.LineasPedido
            .Include(l => l.Pedido)
            .Include(l => l.FamiliaMaterial)
            .Include(l => l.Acabado)
            .Include(l => l.AcabadoInterior)
            .Include(l => l.Adjuntos.Where(a => !a.IsDeleted))
            .FirstOrDefaultAsync(l => l.Id == lineaId, ct);

    public async Task<AdjuntoLineaPedido?> GetAdjuntoByIdAsync(Guid adjuntoId, CancellationToken ct = default)
        => await _ctx.AdjuntosLineaPedido
            .Include(a => a.LineaPedido)
                .ThenInclude(l => l.Pedido)
            .FirstOrDefaultAsync(a => a.Id == adjuntoId, ct);

    public async Task AddAsync(Pedido pedido, CancellationToken ct = default) => await _ctx.Pedidos.AddAsync(pedido, ct);
    public async Task AddLineaAsync(LineaPedido linea, CancellationToken ct = default) => await _ctx.LineasPedido.AddAsync(linea, ct);
    public async Task AddAdjuntoAsync(AdjuntoLineaPedido adjunto, CancellationToken ct = default) => await _ctx.AdjuntosLineaPedido.AddAsync(adjunto, ct);
    public void Update(Pedido pedido) => _ctx.Pedidos.Update(pedido);
    public void Delete(Pedido pedido) => _ctx.Pedidos.Remove(pedido);
    public void DeleteLinea(LineaPedido linea) => _ctx.LineasPedido.Remove(linea);
    public void DeleteAdjunto(AdjuntoLineaPedido adjunto) => _ctx.AdjuntosLineaPedido.Remove(adjunto);
}

public class ConfiguracionEmpresaRepository : IConfiguracionEmpresaRepository
{
    private readonly AppDbContext _ctx;
    public ConfiguracionEmpresaRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<ConfiguracionEmpresa?> GetAsync(CancellationToken ct = default)
        => await _ctx.ConfiguracionEmpresa.OrderBy(c => c.CreatedAt).FirstOrDefaultAsync(ct);

    public async Task AddAsync(ConfiguracionEmpresa config, CancellationToken ct = default)
        => await _ctx.ConfiguracionEmpresa.AddAsync(config, ct);

    public void Update(ConfiguracionEmpresa config) => _ctx.ConfiguracionEmpresa.Update(config);
}

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _ctx;

    public IObraRepository Obras { get; }
    public ITareaRepository Tareas { get; }
    public ICuadrillaRepository Cuadrillas { get; }
    public ICategoriaOperarioRepository CategoriasOperario { get; }
    public IOperarioRepository Operarios { get; }
    public IRegistroHorasRepository RegistrosHoras { get; }
    public IPresupuestoRepository Presupuestos { get; }
    public ILineaPresupuestoMaterialRepository LineasPresupuestoMaterial { get; }
    public ILineaPresupuestoHorasRepository LineasPresupuestoHoras { get; }
    public IMaterialObraRepository MaterialesObra { get; }
    public IPartidaPresupuestoRepository PartidasPresupuesto { get; }
    public ILineaPartidaRepository LineasPartida { get; }
    public IProveedorRepository Proveedores { get; }
    public ITicketPendienteRepository TicketsPendientes { get; }
    public IFamiliaMaterialRepository FamiliasMaterial { get; }
    public IAcabadoRepository Acabados { get; }
    public IArticuloCatalogoRepository ArticulosCatalogo { get; }
    public IPedidoRepository Pedidos { get; }
    public IConfiguracionEmpresaRepository ConfiguracionEmpresa { get; }

    public UnitOfWork(AppDbContext ctx)
    {
        _ctx = ctx;
        Obras = new ObraRepository(ctx);
        Tareas = new TareaRepository(ctx);
        Cuadrillas = new CuadrillaRepository(ctx);
        CategoriasOperario = new CategoriaOperarioRepository(ctx);
        Operarios = new OperarioRepository(ctx);
        RegistrosHoras = new RegistroHorasRepository(ctx);
        Presupuestos = new PresupuestoRepository(ctx);
        LineasPresupuestoMaterial = new LineaPresupuestoMaterialRepository(ctx);
        LineasPresupuestoHoras = new LineaPresupuestoHorasRepository(ctx);
        MaterialesObra = new MaterialObraRepository(ctx);
        PartidasPresupuesto = new PartidaPresupuestoRepository(ctx);
        LineasPartida = new LineaPartidaRepository(ctx);
        Proveedores = new ProveedorRepository(ctx);
        TicketsPendientes = new TicketPendienteRepository(ctx);
        FamiliasMaterial = new FamiliaMaterialRepository(ctx);
        Acabados = new AcabadoRepository(ctx);
        ArticulosCatalogo = new ArticuloCatalogoRepository(ctx);
        Pedidos = new PedidoRepository(ctx);
        ConfiguracionEmpresa = new ConfiguracionEmpresaRepository(ctx);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _ctx.SaveChangesAsync(ct);
}
