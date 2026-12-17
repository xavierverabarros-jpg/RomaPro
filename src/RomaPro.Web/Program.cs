using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules;
using RomaPro.Application.Modules.Asociados;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Services;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Compras.Services;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Application.Modules.Inventarios.Services;
using RomaPro.Application.Modules.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Services;
using RomaPro.Application.Modules.Notificaciones;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Services;
using RomaPro.Application.Modules.Oficios;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Application.Modules.Oficios.Services;
using RomaPro.Application.Modules.Asociados.Services;
using RomaPro.Application.Modules.Core;
using RomaPro.Infrastructure.Auth;
using RomaPro.Infrastructure.Persistence;
using RomaPro.Infrastructure.Persistence.Repositories;
using RomaPro.Infrastructure.Seeder;
using RomaPro.Infrastructure.Storage;
using RomaPro.Web.Authorization;
using RomaPro.Web.Services;
using System.Threading.RateLimiting;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// ─── Cultura fija: español latinoamericano (fechas, números y consultas) ────
var culturaEs419 = new System.Globalization.CultureInfo("es-419");
culturaEs419.NumberFormat.NumberDecimalSeparator = ".";
culturaEs419.NumberFormat.NumberGroupSeparator = ",";
builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("es-419");
        options.SupportedCultures = [culturaEs419];
        options.SupportedUICultures = [culturaEs419];
    });
builder.Services.AddLocalization();

// ─── Persistencia ───────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RomaPro")));

// ─── Identity (PBKDF2 con iteraciones elevadas; cookies endurecidas) ────────
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        // Contraseñas: mín. 10, dígito + mayúscula (hasher PBKDF2 de Identity con salt por usuario)
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        // Anti-fuerza bruta: lockout progresivo
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest
            : Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
        options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.SlidingExpiration = true;
        options.LoginPath = "/Core/Account/Login";
        options.AccessDeniedPath = "/Core/Account/AccesoDenegado";
    });

// Revalidación del SecurityStamp: al cambiar contraseña/roles, la cookie se invalida rápido
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// ─── Autorización RBAC dinámica ─────────────────────────────────────────────
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

// ─── Rate limiting: login y recuperación (anti credential stuffing) ─────────
builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("login", context =>
            context.Connection.RemoteIpAddress is { } ip
                ? RateLimitPartition.GetFixedWindowLimiter(ip.ToString(), _ =>
                    new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) })
                : RateLimitPartition.GetNoLimiter("sin-ip"));
    });

// ─── Application / Infrastructure ───────────────────────────────────────────
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IPermissionChecker, PermissionChecker>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();

// Repositorios
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped(typeof(ICatalogoRepository<>), typeof(CatalogoRepository<>));
builder.Services.AddScoped<IAsociadoRepository, AsociadoRepository>();
builder.Services.AddScoped<IDocumentoAsociadoRepository, DocumentoAsociadoRepository>();
builder.Services.AddScoped<IHomologacionRepository, HomologacionRepository>();
builder.Services.AddScoped<IEmpleadoRepository, EmpleadoRepository>();
builder.Services.AddScoped<IDocumentoEmpleadoRepository, DocumentoEmpleadoRepository>();
builder.Services.AddScoped<ISolicitudAusenciaRepository, SolicitudAusenciaRepository>();
builder.Services.AddScoped<IRequisicionRepository, RequisicionRepository>();
builder.Services.AddScoped<IOrdenDeCompraRepository, OrdenDeCompraRepository>();
builder.Services.AddScoped<IArticuloRepository, ArticuloRepository>();
builder.Services.AddScoped<IBodegaRepository, BodegaRepository>();
builder.Services.AddScoped<IMovimientoInventarioRepository, MovimientoInventarioRepository>();
builder.Services.AddScoped<IConteoFisicoRepository, ConteoFisicoRepository>();
builder.Services.AddScoped<IActivoRepository, ActivoRepository>();
builder.Services.AddScoped<IOrdenTrabajoRepository, OrdenTrabajoRepository>();
builder.Services.AddScoped<IPlanPreventivoRepository, PlanPreventivoRepository>();
builder.Services.AddScoped<IChecklistPlantillaRepository, ChecklistPlantillaRepository>();
builder.Services.AddScoped<IOficioRepository, OficioRepository>();
builder.Services.AddScoped<IOficiosCatalogoRepository, OficiosCatalogoRepository>();
builder.Services.AddScoped<ICotizacionRepository, CotizacionRepository>();
builder.Services.AddScoped<IRecepcionRepository, RecepcionRepository>();
builder.Services.AddScoped<IFacturaRepository, FacturaRepository>();

// Servicios de módulo
builder.Services.AddScoped<IAsociadoService, AsociadoService>();
builder.Services.AddScoped<IDocumentoService, DocumentoService>();
builder.Services.AddScoped<IHomologacionService, HomologacionService>();
builder.Services.AddScoped<IContactoService, ContactoService>();
builder.Services.AddScoped<IEvaluacionService, EvaluacionService>();
builder.Services.AddScoped<IEmpleadoService, EmpleadoService>();
builder.Services.AddScoped<IContratoService, ContratoService>();
builder.Services.AddScoped<IDocumentoEmpleadoService, DocumentoEmpleadoService>();
builder.Services.AddScoped<ISolicitudAusenciaService, SolicitudAusenciaService>();
builder.Services.AddScoped<IAlertaTalentoService, AlertaTalentoService>();
builder.Services.AddScoped<IRequisicionService, RequisicionService>();
builder.Services.AddScoped<IOrdenCompraService, OrdenCompraService>();
builder.Services.AddScoped<IComprasSelectorService, ComprasSelectorService>();
builder.Services.AddScoped<IArticuloService, ArticuloService>();
builder.Services.AddScoped<IBodegaService, BodegaService>();
builder.Services.AddScoped<IMovimientoInventarioService, MovimientoInventarioService>();
builder.Services.AddScoped<IKardexService, KardexService>();
builder.Services.AddScoped<IConteoFisicoService, ConteoFisicoService>();
builder.Services.AddScoped<IInventarioIntegracionService, RomaPro.Infrastructure.Integracion.InventarioIntegracionService>();
builder.Services.AddScoped<IActivoService, RomaPro.Application.Modules.Mantenimiento.Services.ActivoService>();
builder.Services.AddScoped<IOrdenTrabajoService, RomaPro.Application.Modules.Mantenimiento.Services.OrdenTrabajoService>();
builder.Services.AddScoped<IPlanPreventivoService, RomaPro.Application.Modules.Mantenimiento.Services.PlanPreventivoService>();
builder.Services.AddScoped<IIndicadoresService, RomaPro.Application.Modules.Mantenimiento.Services.IndicadoresService>();
builder.Services.AddScoped<INotificacionService, NotificacionService>();
builder.Services.AddScoped<IAlertasService, AlertasService>();
builder.Services.AddScoped<IEnvioEmailService, EnvioEmailService>();
builder.Services.AddScoped<INotificacionDispatcher, RomaPro.Infrastructure.Integracion.NotificacionDispatcher>();

// Motor de email (outbox + worker SMTP): opciones desde sección "Smtp" (user-secrets/appsettings).
// Sin Host configurado opera en modo bandeja interna (el worker no envía, no falla).
builder.Services.Configure<RomaPro.Application.Modules.Notificaciones.Interfaces.SmtpOptions>(
    builder.Configuration.GetSection(RomaPro.Application.Modules.Notificaciones.Interfaces.SmtpOptions.SectionName));
builder.Services.AddScoped<RomaPro.Application.Modules.Notificaciones.Interfaces.IEmailSender, RomaPro.Infrastructure.Notificaciones.SmtpEmailSender>();
builder.Services.AddHostedService<RomaPro.Infrastructure.Notificaciones.EnvioEmailWorker>();
builder.Services.AddScoped<IOficioService, OficioService>();
builder.Services.AddScoped<IOficiosCatalogoService, OficiosCatalogoService>();
builder.Services.AddScoped<RomaPro.Application.Modules.Oficios.Interfaces.IPdfFirmaVerifier, RomaPro.Infrastructure.Oficios.PdfFirmaVerifier>();
builder.Services.AddScoped<ICotizacionService, CotizacionService>();
builder.Services.AddScoped<IRecepcionService, RecepcionService>();
builder.Services.AddScoped<IFacturaService, FacturaService>();
builder.Services.AddScoped<RomaPro.Infrastructure.Export.IExportService, RomaPro.Infrastructure.Export.ExportService>();

// Storage de archivos fuera de wwwroot
builder.Services.AddSingleton<IFileStorage>(_ =>
    new FileStorage(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "documentos")));

// Registro de módulos (extensibilidad: módulo nuevo = clase + esta línea)

builder.Services.AddScoped<IModuloRegistro, ModuloCore>();
builder.Services.AddScoped<IModuloRegistro, ModuloAsociados>();
builder.Services.AddScoped<IModuloRegistro, ModuloTalentoHumano>();
builder.Services.AddScoped<IModuloRegistro, ModuloCompras>();
builder.Services.AddScoped<IModuloRegistro, ModuloInventarios>();
builder.Services.AddScoped<IModuloRegistro, ModuloMantenimiento>();
builder.Services.AddScoped<IModuloRegistro, ModuloNotificaciones>();
builder.Services.AddScoped<IModuloRegistro, ModuloOficios>();

// ─── MVC + antiforgery global ───────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddAntiforgery(options =>
    {
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest
            : Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
    });

var app = builder.Build();

// ─── Migración + seed ───────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var seeder = ActivatorUtilities.CreateInstance<DbSeeder>(
        scope.ServiceProvider, app.Environment.IsProduction());
    await seeder.EjecutarAsync();
}

// ─── Pipeline (orden Zero Trust) ────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 y otros códigos de estado: reutiliza la página de error con el layout (no la página fea del servidor)
app.UseStatusCodePagesWithReExecute("/Home/Error", "?codigo={0}");

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseStaticFiles();
app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Cabeceras de seguridad (Defense in Depth)
app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        // DENY salvo el visor de documentos (el preview embebido es un iframe del mismo origen)
        if (context.Request.Path.StartsWithSegments("/Oficios/Oficios/VerDocumento"))
            context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
        else
            context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("Referrer-Policy", "no-referrer");
        await next();
    });

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
