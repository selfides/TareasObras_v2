using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Domain.Common;
using TareasObras.Domain.Entities;

namespace TareasObras.Infrastructure.Persistence;

// Extendemos IdentityUser para agregar datos del usuario
public class AppUser : IdentityUser
{
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid? OperarioId { get; set; }
    public Operario? Operario { get; set; }
}


public class AppDbContext : IdentityDbContext<AppUser>
{
    private readonly ICurrentUserService _currentUser;

    public DbSet<Obra> Obras => Set<Obra>();
    public DbSet<Tarea> Tareas => Set<Tarea>();
    public DbSet<Cuadrilla> Cuadrillas => Set<Cuadrilla>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Operario> Operarios => Set<Operario>();
    public DbSet<CategoriaOperario> CategoriasOperario => Set<CategoriaOperario>();
    public DbSet<RegistroHoras> RegistrosHoras => Set<RegistroHoras>();
    public DbSet<Presupuesto> Presupuestos => Set<Presupuesto>();
    public DbSet<PartidaPresupuesto> PartidasPresupuesto => Set<PartidaPresupuesto>();
    public DbSet<LineaPartida> LineasPartida => Set<LineaPartida>();
    public DbSet<LineaPresupuestoMaterial> LineasPresupuestoMaterial => Set<LineaPresupuestoMaterial>();
    public DbSet<LineaPresupuestoHoras> LineasPresupuestoHoras => Set<LineaPresupuestoHoras>();
    public DbSet<MaterialObra> MaterialesObra => Set<MaterialObra>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<TicketPendiente> TicketsPendientes => Set<TicketPendiente>();
    public DbSet<Secuencia> Secuencias => Set<Secuencia>();
    public DbSet<ConfiguracionNumeracion> ConfiguracionesNumeracion => Set<ConfiguracionNumeracion>();
    public DbSet<FamiliaMaterial> FamiliasMaterial => Set<FamiliaMaterial>();
    public DbSet<Acabado> Acabados => Set<Acabado>();
    public DbSet<ArticuloCatalogo> ArticulosCatalogo => Set<ArticuloCatalogo>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<LineaPedido> LineasPedido => Set<LineaPedido>();
    public DbSet<AdjuntoLineaPedido> AdjuntosLineaPedido => Set<AdjuntoLineaPedido>();
    public DbSet<ConfiguracionEmpresa> ConfiguracionEmpresa => Set<ConfiguracionEmpresa>();

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Renombrar tablas de Identity para mayor claridad
        builder.Entity<AppUser>().ToTable("Usuarios");
        builder.Entity<IdentityRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UsuarioRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UsuarioClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UsuarioLogins");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<string>>().ToTable("UsuarioTokens");

        // Soft delete global filter
        builder.Entity<Obra>().HasQueryFilter(o => !o.IsDeleted);
        builder.Entity<Tarea>().HasQueryFilter(t => !t.IsDeleted);
        builder.Entity<Cuadrilla>().HasQueryFilter(c => !c.IsDeleted);
        builder.Entity<Operario>().HasQueryFilter(o => !o.IsDeleted);
        builder.Entity<CategoriaOperario>().HasQueryFilter(c => !c.IsDeleted);
        builder.Entity<Presupuesto>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<PartidaPresupuesto>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<LineaPresupuestoMaterial>().HasQueryFilter(l => !l.IsDeleted);
        builder.Entity<LineaPresupuestoHoras>().HasQueryFilter(l => !l.IsDeleted);
        builder.Entity<LineaPartida>().HasQueryFilter(l => !l.IsDeleted);
        builder.Entity<RegistroHoras>().HasQueryFilter(r => !r.IsDeleted);
        builder.Entity<MaterialObra>().HasQueryFilter(m => !m.IsDeleted);
        builder.Entity<Proveedor>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<TicketPendiente>().HasQueryFilter(t => !t.IsDeleted);
        builder.Entity<FamiliaMaterial>().HasQueryFilter(f => !f.IsDeleted);
        builder.Entity<Acabado>().HasQueryFilter(a => !a.IsDeleted);
        builder.Entity<ArticuloCatalogo>().HasQueryFilter(a => !a.IsDeleted);
        builder.Entity<Pedido>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<LineaPedido>().HasQueryFilter(l => !l.IsDeleted);
        builder.Entity<AdjuntoLineaPedido>().HasQueryFilter(a => !a.IsDeleted);
        builder.Entity<ConfiguracionEmpresa>().HasQueryFilter(c => !c.IsDeleted);

        // Presupuesto → Obra
        builder.Entity<Presupuesto>()
            .HasOne(p => p.Obra)
            .WithMany(o => o.Presupuestos)
            .HasForeignKey(p => p.ObraId)
            .OnDelete(DeleteBehavior.Cascade);

        // LineaPresupuestoMaterial → Presupuesto
        builder.Entity<LineaPresupuestoMaterial>()
            .HasOne(l => l.Presupuesto)
            .WithMany(p => p.LineasMaterial)
            .HasForeignKey(l => l.PresupuestoId)
            .OnDelete(DeleteBehavior.Cascade);

        // LineaPresupuestoHoras → Presupuesto + CategoriaOperario
        builder.Entity<LineaPresupuestoHoras>()
            .HasOne(l => l.Presupuesto)
            .WithMany(p => p.LineasHoras)
            .HasForeignKey(l => l.PresupuestoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<LineaPresupuestoHoras>()
            .HasOne(l => l.Categoria)
            .WithMany(c => c.LineasPresupuesto)
            .HasForeignKey(l => l.CategoriaOperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Operario → CategoriaOperario
        builder.Entity<Operario>()
            .HasOne(o => o.Categoria)
            .WithMany(c => c.Operarios)
            .HasForeignKey(o => o.CategoriaOperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Operario → Cuadrilla
        builder.Entity<Operario>()
            .HasOne(o => o.Cuadrilla)
            .WithMany(c => c.Operarios)
            .HasForeignKey(o => o.CuadrillaId)
            .OnDelete(DeleteBehavior.SetNull);

        // RegistroHoras → Obra, Operario, CategoriaOperario
        builder.Entity<RegistroHoras>()
            .HasOne(r => r.Obra)
            .WithMany(o => o.RegistrosHoras)
            .HasForeignKey(r => r.ObraId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RegistroHoras>()
            .HasOne(r => r.Operario)
            .WithMany(o => o.RegistrosHoras)
            .HasForeignKey(r => r.OperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<RegistroHoras>()
            .HasOne(r => r.Categoria)
            .WithMany(c => c.RegistrosHoras)
            .HasForeignKey(r => r.CategoriaOperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<RegistroHoras>()
            .HasOne(r => r.Tarea)
            .WithMany()
            .HasForeignKey(r => r.TareaId)
            .OnDelete(DeleteBehavior.SetNull);

        // MaterialObra → Obra
        builder.Entity<MaterialObra>()
            .HasOne(m => m.Obra)
            .WithMany(o => o.Materiales)
            .HasForeignKey(m => m.ObraId)
            .OnDelete(DeleteBehavior.Cascade);

        // MaterialObra → Proveedor
        builder.Entity<MaterialObra>()
            .HasOne(m => m.Proveedor)
            .WithMany()
            .HasForeignKey(m => m.ProveedorId)
            .OnDelete(DeleteBehavior.SetNull);

        // MaterialObra → LineaPartida
        builder.Entity<MaterialObra>()
            .HasOne(m => m.LineaPartida)
            .WithMany()
            .HasForeignKey(m => m.LineaPartidaId)
            .OnDelete(DeleteBehavior.NoAction);

        // Presupuesto: versión única por obra en estado Aprobado
        builder.Entity<Presupuesto>()
            .HasIndex(p => new { p.ObraId, p.Version })
            .IsUnique();

        // ─── Numeración ───────────────────────────────────────────────────
        builder.Entity<Secuencia>(e =>
        {
            e.ToTable("Secuencias");
            e.HasKey(s => new { s.Clave, s.Anio });
            e.Property(s => s.Clave).HasMaxLength(100);
        });

        builder.Entity<ConfiguracionNumeracion>(e =>
        {
            e.ToTable("ConfiguracionesNumeracion");
            e.HasKey(c => c.Tipo);
            e.Property(c => c.Tipo).ValueGeneratedNever();
            e.Property(c => c.Formato).IsRequired().HasMaxLength(50);
            e.Property(c => c.UpdatedBy).HasMaxLength(256);
            e.HasData(
                new ConfiguracionNumeracion { Tipo = Domain.Enums.TipoNumeracion.Obra,        Formato = "OBR-{yyyy}-{n}", Relleno = 4, ReinicioAnual = true },
                new ConfiguracionNumeracion { Tipo = Domain.Enums.TipoNumeracion.Presupuesto, Formato = "PRE-{yyyy}-{n}", Relleno = 4, ReinicioAnual = true },
                new ConfiguracionNumeracion { Tipo = Domain.Enums.TipoNumeracion.Tarea,       Formato = "{obra}-T{n}",    Relleno = 3, ReinicioAnual = false },
                new ConfiguracionNumeracion { Tipo = Domain.Enums.TipoNumeracion.Pedido,      Formato = "PED-{yyyy}-{n}", Relleno = 4, ReinicioAnual = true });
        });

        // Decimales precision
        builder.Entity<CategoriaOperario>()
            .Property(c => c.CosteHoraBase).HasPrecision(10, 2);
        builder.Entity<RegistroHoras>()
            .Property(r => r.Horas).HasPrecision(6, 2);
        builder.Entity<RegistroHoras>()
            .Property(r => r.CosteHoraAplicado).HasPrecision(10, 2);
        builder.Entity<LineaPresupuestoMaterial>()
            .Property(l => l.Cantidad).HasPrecision(12, 3);
        builder.Entity<LineaPresupuestoMaterial>()
            .Property(l => l.PrecioUnitario).HasPrecision(10, 2);
        builder.Entity<LineaPresupuestoHoras>()
            .Property(l => l.HorasEstimadas).HasPrecision(8, 2);
        builder.Entity<LineaPresupuestoHoras>()
            .Property(l => l.CosteHoraEstimado).HasPrecision(10, 2);
        builder.Entity<MaterialObra>()
            .Property(m => m.Cantidad).HasPrecision(12, 3);
        builder.Entity<MaterialObra>()
            .Property(m => m.PrecioUnitario).HasPrecision(10, 2);
        builder.Entity<MaterialObra>()
            .Property(m => m.PorcentajeIva).HasPrecision(5, 2);
        builder.Entity<MaterialObra>()
            .Property(m => m.ImporteIva).HasPrecision(10, 2);
        builder.Entity<MaterialObra>()
            .Property(m => m.BaseImponible).HasPrecision(10, 2);
        builder.Entity<MaterialObra>()
            .Property(m => m.DocumentoAdjuntoUrl).HasMaxLength(500);
        builder.Entity<MaterialObra>()
            .Property(m => m.DocumentoHash).HasMaxLength(128);
        builder.Entity<MaterialObra>()
            .Property(m => m.CifProveedor).HasMaxLength(30);
        builder.Entity<MaterialObra>()
            .HasIndex(m => m.DocumentoHash);
        builder.Entity<LineaPartida>()
            .Property(l => l.PrecioUnitario).HasPrecision(10, 2);
        builder.Entity<PartidaPresupuesto>()
            .Property(p => p.ImporteBeneficioMaterial).HasPrecision(12, 2);

        builder.Entity<TicketPendiente>()
            .HasOne(t => t.Obra)
            .WithMany()
            .HasForeignKey(t => t.ObraId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TicketPendiente>()
            .Property(t => t.DocumentoUrl).HasMaxLength(500);
        builder.Entity<TicketPendiente>()
            .Property(t => t.DocumentoHash).HasMaxLength(128);
        builder.Entity<TicketPendiente>()
            .HasIndex(t => t.DocumentoHash);
        builder.Entity<TicketPendiente>()
            .Property(t => t.TotalEstimado).HasPrecision(12, 2);

        builder.Entity<AppUser>()
            .HasOne(u => u.Operario)
            .WithMany()
            .HasForeignKey(u => u.OperarioId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<RegistroHoras>()
            .Property(r => r.LatitudInicio).HasPrecision(10, 7);
        builder.Entity<RegistroHoras>()
            .Property(r => r.LongitudInicio).HasPrecision(10, 7);
        builder.Entity<RegistroHoras>()
            .Property(r => r.LatitudFin).HasPrecision(10, 7);
        builder.Entity<RegistroHoras>()
            .Property(r => r.LongitudFin).HasPrecision(10, 7);

        // ─── Pedidos, Familias, Acabados, Catálogo y Adjuntos de Forma ────
        builder.Entity<MaterialObra>()
            .HasOne(m => m.LineaPedido)
            .WithMany()
            .HasForeignKey(m => m.LineaPedidoId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<FamiliaMaterial>(e =>
        {
            e.ToTable("FamiliasMaterial");
            e.Property(f => f.Codigo).IsRequired().HasMaxLength(30);
            e.Property(f => f.Nombre).IsRequired().HasMaxLength(100);
            e.Property(f => f.Descripcion).HasMaxLength(500);
            e.Property(f => f.MaterialDefecto).HasMaxLength(80);
            e.Property(f => f.UnidadDefecto).IsRequired().HasMaxLength(20);
            e.HasIndex(f => f.Codigo).IsUnique().HasFilter("\"IsDeleted\" = false");
            e.HasOne(f => f.FamiliaPadre)
                .WithMany(f => f.Subfamilias)
                .HasForeignKey(f => f.FamiliaPadreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Acabado>(e =>
        {
            e.ToTable("Acabados");
            e.Property(a => a.Codigo).IsRequired().HasMaxLength(40);
            e.Property(a => a.Nombre).IsRequired().HasMaxLength(120);
            e.Property(a => a.ColorHex).HasMaxLength(7);
            e.Property(a => a.IncrementoPorcentaje).HasPrecision(5, 2);
            e.HasIndex(a => a.Codigo).IsUnique().HasFilter("\"IsDeleted\" = false");
        });

        builder.Entity<ArticuloCatalogo>(e =>
        {
            e.ToTable("ArticulosCatalogo");
            e.Property(a => a.Referencia).IsRequired().HasMaxLength(60);
            e.Property(a => a.Descripcion).IsRequired().HasMaxLength(250);
            e.Property(a => a.UnidadBase).IsRequired().HasMaxLength(20);
            e.Property(a => a.PrecioCosteBase).HasPrecision(10, 2);
            e.Property(a => a.LargoComercialMm).HasPrecision(10, 2);
            e.Property(a => a.PesoKgPorMetro).HasPrecision(8, 3);
            e.Property(a => a.DespunteMm).HasPrecision(6, 2);
            e.Property(a => a.AnchoComercialMm).HasPrecision(10, 2);
            e.Property(a => a.AltoComercialMm).HasPrecision(10, 2);
            e.Property(a => a.EspesorMm).HasPrecision(8, 2);
            e.Property(a => a.PesoKgPorM2).HasPrecision(8, 3);
            e.Property(a => a.MinimoFacturableM2).HasPrecision(6, 3);
            e.HasIndex(a => new { a.FamiliaMaterialId, a.Referencia }).IsUnique().HasFilter("\"IsDeleted\" = false");
            e.HasOne(a => a.FamiliaMaterial)
                .WithMany()
                .HasForeignKey(a => a.FamiliaMaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.ProveedorHabitual)
                .WithMany()
                .HasForeignKey(a => a.ProveedorHabitualId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Pedido>(e =>
        {
            e.ToTable("Pedidos");
            e.Property(p => p.Numero).IsRequired().HasMaxLength(40);
            e.Property(p => p.DireccionEntrega).HasMaxLength(300);
            e.Property(p => p.ReferenciaProveedor).HasMaxLength(80);
            e.Property(p => p.Observaciones).HasMaxLength(1000);
            e.HasIndex(p => p.Numero).IsUnique();
            e.HasOne(p => p.Obra)
                .WithMany()
                .HasForeignKey(p => p.ObraId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(p => p.Proveedor)
                .WithMany()
                .HasForeignKey(p => p.ProveedorId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<LineaPedido>(e =>
        {
            e.ToTable("LineasPedido");
            e.Property(l => l.Referencia).HasMaxLength(80);
            e.Property(l => l.Descripcion).IsRequired().HasMaxLength(300);
            e.Property(l => l.Material).HasMaxLength(80);
            e.Property(l => l.AcabadoTexto).HasMaxLength(120);
            e.Property(l => l.AcabadoInteriorTexto).HasMaxLength(120);
            e.Property(l => l.Unidad).IsRequired().HasMaxLength(20);
            e.Property(l => l.Cantidad).HasPrecision(12, 3);
            e.Property(l => l.CantidadRecibida).HasPrecision(12, 3);
            e.Property(l => l.LargoMm).HasPrecision(10, 2);
            e.Property(l => l.AnchoMm).HasPrecision(10, 2);
            e.Property(l => l.AltoMm).HasPrecision(10, 2);
            e.Property(l => l.EspesorMm).HasPrecision(8, 2);
            e.Property(l => l.PesoUnitarioKg).HasPrecision(10, 3);
            e.Property(l => l.PesoTotalKg).HasPrecision(12, 3);
            e.Property(l => l.PrecioUnitario).HasPrecision(10, 2);
            e.Property(l => l.FormaTipo).HasMaxLength(60);
            e.Property(l => l.Observaciones).HasMaxLength(500);
            e.HasOne(l => l.Pedido)
                .WithMany(p => p.Lineas)
                .HasForeignKey(l => l.PedidoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(l => l.FamiliaMaterial)
                .WithMany()
                .HasForeignKey(l => l.FamiliaMaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(l => l.ArticuloCatalogo)
                .WithMany()
                .HasForeignKey(l => l.ArticuloCatalogoId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(l => l.Acabado)
                .WithMany()
                .HasForeignKey(l => l.AcabadoId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(l => l.AcabadoInterior)
                .WithMany()
                .HasForeignKey(l => l.AcabadoInteriorId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(l => l.LineaPartida)
                .WithMany()
                .HasForeignKey(l => l.LineaPartidaId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<AdjuntoLineaPedido>(e =>
        {
            e.ToTable("AdjuntosLineaPedido");
            e.Property(a => a.NombreArchivoOriginal).IsRequired().HasMaxLength(255);
            e.Property(a => a.MimeType).IsRequired().HasMaxLength(100);
            e.Property(a => a.ArchivoOriginalUrl).HasMaxLength(500);
            e.Property(a => a.GeometriaJson).HasColumnType("jsonb");
            e.Property(a => a.ReferenciaCara).HasMaxLength(100);
            e.Property(a => a.Observaciones).HasMaxLength(500);
            e.HasOne(a => a.LineaPedido)
                .WithMany(l => l.Adjuntos)
                .HasForeignKey(a => a.LineaPedidoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConfiguracionEmpresa>(e =>
        {
            e.ToTable("ConfiguracionEmpresa");
            e.Property(c => c.NombreComercial).IsRequired().HasMaxLength(150);
            e.Property(c => c.RazonSocial).HasMaxLength(200);
            e.Property(c => c.CifNif).HasMaxLength(30);
            e.Property(c => c.Direccion).HasMaxLength(300);
            e.Property(c => c.CodigoPostal).HasMaxLength(15);
            e.Property(c => c.Poblacion).HasMaxLength(120);
            e.Property(c => c.Provincia).HasMaxLength(120);
            e.Property(c => c.Telefono).HasMaxLength(40);
            e.Property(c => c.Email).HasMaxLength(150);
            e.Property(c => c.Web).HasMaxLength(200);
            e.Property(c => c.DireccionTallerEntrega).HasMaxLength(300);
            e.Property(c => c.NotasPiePedido).HasMaxLength(500);
            e.Property(c => c.LogoUrl).HasMaxLength(500);
            e.Property(c => c.LogoMimeType).HasMaxLength(100);
        });
    }



    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Auto-audit: set CreatedBy / UpdatedBy / timestamps
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedBy = _currentUser.UserName;
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedBy = _currentUser.UserName;
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;
                case EntityState.Deleted:
                    // Soft delete
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }

        return base.SaveChangesAsync(ct);
    }
}
