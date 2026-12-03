using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TareasObras.Application.Common.Interfaces;
using TareasObras.Infrastructure.Audit;
using TareasObras.Infrastructure.Identity;
using TareasObras.Infrastructure.Persistence;
using TareasObras.Infrastructure.Persistence.Repositories;

using TareasObras.Infrastructure.Storage;
using TareasObras.Infrastructure.Services;

namespace TareasObras.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // ─── Database ──────────────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(
                config.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name));
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });

        // ─── Identity ──────────────────────────────────────────────────────
        services.AddIdentity<AppUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireUppercase = true;
            options.Password.RequireDigit = true;
            options.Password.RequireNonAlphanumeric = false;
            options.User.RequireUniqueEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        // ─── JWT Authentication ────────────────────────────────────────────
        var jwtSettings = config.GetSection("JwtSettings");
        var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false; // true en producción
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwtSettings["Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        // ─── Repositories & Services ───────────────────────────────────────
        services.AddHttpContextAccessor();
        services.AddHttpClient();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<INumeracionService, NumeracionService>();
        services.AddScoped<IDxfParserService, DxfParserService>();
        services.AddHttpClient<ICroquisIaService, GeminiCroquisIaService>();
        services.AddHttpClient<IFacturaOcrService, GeminiFacturaOcrService>();
        services.AddHttpClient<IPresupuestoOcrService, GeminiPresupuestoOcrService>();

        return services;
    }
}

// ─── Database Seeder ───────────────────────────────────────────────────────
public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await ctx.Database.MigrateAsync();

        // Crear roles si no existen
        foreach (var rol in new[] { "Admin", "Supervisor", "Operario" })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // Crear usuario Admin por defecto
        var adminEmail = "admin@tareasObras.com";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                Nombre = "Administrador",
                Apellidos = "Sistema",
                Activo = true,
                EmailConfirmed = true
            };
            await userManager.CreateAsync(admin, "Admin@1234");
            await userManager.AddToRoleAsync(admin, "Admin");
        }

        // Seed inicial idempotente de Familias de Material
        if (!await ctx.FamiliasMaterial.AnyAsync())
        {
            var familias = new[]
            {
                Domain.Entities.FamiliaMaterial.Create("ACC-HER",    "Accesorios y Herrajes",          Domain.Enums.TipoLineaPedido.Accesorio, "Herrajes, manillas, bisagras, cierres y juntas", null, null,        "ud",    Domain.Enums.UnidadPrecioPedido.PorUnidad,        true,  false, false, 10),
                Domain.Entities.FamiliaMaterial.Create("PERF-ALU",   "Perfilería Aluminio",            Domain.Enums.TipoLineaPedido.Barra,     "Barras y perfiles de aluminio (RPT y frío)",     null, "Aluminio",  "barra", Domain.Enums.UnidadPrecioPedido.PorMetroLineal,   true,  true,  true,  20),
                Domain.Entities.FamiliaMaterial.Create("PERF-FE",    "Perfilería Hierro / Acero",      Domain.Enums.TipoLineaPedido.Barra,     "Tubos, pletinas y perfiles de hierro/acero",     null, "Hierro",    "barra", Domain.Enums.UnidadPrecioPedido.PorKg,            true,  false, true,  30),
                Domain.Entities.FamiliaMaterial.Create("PERF-PVC",   "Perfilería PVC",                 Domain.Enums.TipoLineaPedido.Barra,     "Barras y perfiles de carpintería PVC",           null, "PVC",       "barra", Domain.Enums.UnidadPrecioPedido.PorMetroLineal,   true,  true,  true,  40),
                Domain.Entities.FamiliaMaterial.Create("PERF-PLA",   "Perfilería Plástico / Técnico",  Domain.Enums.TipoLineaPedido.Barra,     "Perfiles plásticos, poliamida y técnicos",       null, "Plástico",  "barra", Domain.Enums.UnidadPrecioPedido.PorMetroLineal,   true,  false, true,  50),
                Domain.Entities.FamiliaMaterial.Create("VIDRIO",     "Vidrios y Acristalamientos",     Domain.Enums.TipoLineaPedido.Vidrio,    "Vidrios monolíticos, laminares y cámara",        null, "Vidrio",    "pieza", Domain.Enums.UnidadPrecioPedido.PorMetroCuadrado, false, false, false, 60),
                Domain.Entities.FamiliaMaterial.Create("CHAPA-ALU",  "Chapas de Aluminio",             Domain.Enums.TipoLineaPedido.Chapa,     "Planchas y remates de chapa de aluminio",        null, "Aluminio",  "chapa", Domain.Enums.UnidadPrecioPedido.PorMetroCuadrado, true,  false, true,  70),
                Domain.Entities.FamiliaMaterial.Create("CHAPA-FE",   "Chapas de Hierro / Acero",       Domain.Enums.TipoLineaPedido.Chapa,     "Chapas de hierro, acero negro y galvanizado",    null, "Hierro",    "chapa", Domain.Enums.UnidadPrecioPedido.PorKg,            true,  false, true,  80),
                Domain.Entities.FamiliaMaterial.Create("CHAPA-INOX", "Chapas Acero Inoxidable",        Domain.Enums.TipoLineaPedido.Chapa,     "Chapas de acero inoxidable AISI 304/316",        null, "Acero Inox","chapa", Domain.Enums.UnidadPrecioPedido.PorKg,            true,  false, true,  90),
                Domain.Entities.FamiliaMaterial.Create("CHAPA-COMP", "Paneles / Chapas Composite",     Domain.Enums.TipoLineaPedido.Chapa,     "Panel sándwich y composite aluminio",            null, "Composite", "chapa", Domain.Enums.UnidadPrecioPedido.PorMetroCuadrado, true,  true,  true,  100),
                Domain.Entities.FamiliaMaterial.Create("CONSUM",     "Consumibles y Varios",           Domain.Enums.TipoLineaPedido.Otro,      "Siliconas, tornillería a granel, espumas, portes", null, null,      "ud",    Domain.Enums.UnidadPrecioPedido.PorUnidad,        false, false, false, 110)
            };
            await ctx.FamiliasMaterial.AddRangeAsync(familias);
            await ctx.SaveChangesAsync();
        }

        // Seed inicial idempotente de Acabados básicos
        if (!await ctx.Acabados.AnyAsync())
        {
            var acabados = new[]
            {
                Domain.Entities.Acabado.Create("BRUTO",       "Bruto / Sin tratamiento",      Domain.Enums.GrupoAcabado.Bruto,       "#CBD5E1", 0m),
                Domain.Entities.Acabado.Create("RAL9010B",    "Lacado Blanco RAL 9010",       Domain.Enums.GrupoAcabado.Lacado,      "#F8FAFC", 0m),
                Domain.Entities.Acabado.Create("RAL7016T",    "Lacado Gris Antracita RAL 7016 Texturado", Domain.Enums.GrupoAcabado.Lacado, "#383E42", 12m),
                Domain.Entities.Acabado.Create("RAL9005T",    "Lacado Negro RAL 9005 Texturado", Domain.Enums.GrupoAcabado.Lacado,   "#18181B", 12m),
                Domain.Entities.Acabado.Create("ANOD-PLATA",  "Anodizado Plata Mate",         Domain.Enums.GrupoAcabado.Anodizado,   "#94A3B8", 8m),
                Domain.Entities.Acabado.Create("ANOD-INOX",   "Anodizado Inox Cepillado",     Domain.Enums.GrupoAcabado.Anodizado,   "#64748B", 15m),
                Domain.Entities.Acabado.Create("GALV",        "Galvanizado",                  Domain.Enums.GrupoAcabado.Galvanizado, "#A1A1AA", 5m),
                Domain.Entities.Acabado.Create("INOX-SAT",    "Acero Inox Satinado",          Domain.Enums.GrupoAcabado.Inox,        "#D4D4D8", 0m),
                Domain.Entities.Acabado.Create("FOL-ROBLE",   "Foliado Roble Dorado",         Domain.Enums.GrupoAcabado.FoliadoPVC,  "#B45309", 18m)
            };
            await ctx.Acabados.AddRangeAsync(acabados);
            await ctx.SaveChangesAsync();
        }
    }
}
