using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RomaPro.Application.Modules;
using RomaPro.Application.Modules.Core;
using RomaPro.Application.Modules.TalentoHumano;
using THP = RomaPro.Application.Modules.TalentoHumano.TalentoHumanoPermissions;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.Oficios;
using MPP = RomaPro.Application.Modules.Mantenimiento.MantenimientoPermissions;
using NPP = RomaPro.Application.Modules.Notificaciones.NotificacionesPermissions;
using OPP = RomaPro.Application.Modules.Oficios.OficiosPermissions;
using IPP = RomaPro.Application.Modules.Inventarios.InventariosPermissions;
using CPP = RomaPro.Application.Modules.Compras.ComprasPermissions;
using RomaPro.Domain.Entities.Core;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Seeder;

/// <summary>
/// Seeder idempotente: sincroniza catálogo de permisos desde los IModuloRegistro,
/// crea roles base con su matriz de permisos, usuario admin (password desde
/// configuración/user-secrets, NUNCA en código), menú y catálogos de Asociados.
/// Nunca borra datos de negocio.
/// </summary>
public class DbSeeder(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles,
    IEnumerable<IModuloRegistro> modulos,
    IConfiguration config,
    ILogger<DbSeeder> logger,
    bool esProduccion)
{
    public async Task EjecutarAsync()
    {
        await db.Database.MigrateAsync();

        await SembrarRolesAsync();
        await SincronizarPermisosAsync();
        await AsignarPermisosBaseAsync();
        await SembrarAdminAsync();
        await SincronizarMenuAsync();
        await SembrarCatalogosAsociadosAsync();
        await SembrarCatalogosTalentoHumanoAsync();
        await SembrarCatalogosComprasAsync();
        await SembrarCatalogosInventariosAsync();
        await SembrarCatalogosMantenimientoAsync();
        await SembrarCatalogosOficiosAsync();

        logger.LogInformation("Seeder completado.");
    }

    private static readonly string[] RolesBase = ["Administrador", "Gerencia", "Jefatura", "Empleado"];

    private async Task SembrarRolesAsync()
    {
        foreach (var nombre in RolesBase)
        {
            if (!await roles.RoleExistsAsync(nombre))
                await roles.CreateAsync(new ApplicationRole(nombre));
        }
    }

    private async Task SincronizarPermisosAsync()
    {
        var existentes = await db.Permisos.ToDictionaryAsync(p => p.Codigo);
        foreach (var modulo in modulos)
        {
            foreach (var def in modulo.Permisos)
            {
                if (!existentes.TryGetValue(def.Codigo, out var permiso))
                {
                    permiso = new Permiso
                    {
                        Codigo = def.Codigo, Modulo = def.Modulo,
                        Pantalla = def.Pantalla, Accion = def.Accion,
                        Descripcion = def.Descripcion
                    };
                    db.Permisos.Add(permiso);
                    existentes[def.Codigo] = permiso;
                }
            }
        }
        await db.SaveChangesAsync();
    }

    private async Task AsignarPermisosBaseAsync()
    {
        var admin = await roles.FindByNameAsync("Administrador");
        var gerencia = await roles.FindByNameAsync("Gerencia");
        var jefatura = await roles.FindByNameAsync("Jefatura");
        var empleado = await roles.FindByNameAsync("Empleado");

        var todos = await db.Permisos.ToListAsync();

        // Admin: todo
        await AsignarAsync(admin!, todos.Select(p => p.Id));

        // Gerencia: consulta (Ver/Acceder/Ejecutar) + aprobación nivel 2 de Compras
        var codigosGerencia = new HashSet<string>
        {
            CPP.Acceder, CPP.RequisicionVer, CPP.OrdenVer, CPP.AprobarNivel2, CPP.Exportar,
            CPP.CotizacionVer, CPP.CotizacionEditar, CPP.RecepcionVer, CPP.RecepcionRegistrar, CPP.FacturaVer, CPP.FacturaEditar,
            IPP.Acceder, IPP.ArticuloVer, IPP.BodegaVer, IPP.MovimientoVer, IPP.KardexVer, IPP.Exportar,
            MPP.Acceder, MPP.ActivoVer, MPP.OrdenVer, MPP.PlanVer, MPP.IndicadoresVer, MPP.Exportar,
            NPP.Acceder, NPP.BandejaVer, NPP.AlertasVer,
            OPP.Acceder, OPP.OficioVer, OPP.Exportar
        };
        await AsignarAsync(gerencia!, todos
            .Where(p => (p.Accion is "Ver" or "Acceder" or "Ejecutar" && p.Pantalla != "Homologacion")
                        || codigosGerencia.Contains(p.Codigo))
            .Select(p => p.Id));

        // Jefatura: Asociados y TalentoHumano completos + Compras SOLO hasta nivel 1
        // (estricto: sin AprobarNivel2/3; la seguridad real la da el estado + el permiso)
        var codigosJefaturaCompras = new HashSet<string>
        {
            CPP.Acceder, CPP.RequisicionVer, CPP.RequisicionCrear, CPP.RequisicionEditar,
            CPP.AprobarNivel1, CPP.OrdenVer, CPP.Exportar,
            CPP.CotizacionVer, CPP.CotizacionEditar, CPP.RecepcionVer, CPP.RecepcionRegistrar, CPP.FacturaVer, CPP.FacturaEditar
        };
        // Jefatura en Inventarios: todo excepto MovimientoRegistrar y ArticuloAnular
        var codigosJefaturaInv = new HashSet<string>
        {
            IPP.Acceder, IPP.ArticuloVer, IPP.ArticuloCrear, IPP.ArticuloEditar,
            IPP.BodegaVer, IPP.BodegaEditar, IPP.MovimientoVer, IPP.KardexVer, IPP.Exportar
        };
        // Jefatura en Mantenimiento: completo excepto anular activos y anular órdenes
        var codigosJefaturaMant = new HashSet<string>
        {
            MPP.Acceder, MPP.ActivoVer, MPP.ActivoCrear, MPP.ActivoEditar,
            MPP.OrdenVer, MPP.OrdenCrear, MPP.OrdenEditar, MPP.OrdenEjecutar,
            MPP.PlanVer, MPP.PlanEditar, MPP.IndicadoresVer, MPP.Exportar
        };
        // Notificaciones: bandeja para todos; el panel de alertas solo Jefatura/Gerencia
        var codigosJefaturaNotif = new HashSet<string>
        {
            NPP.Acceder, NPP.BandejaVer, NPP.AlertasVer
        };
        // Jefatura en Oficios: flujo completo (crear/revisar/responder) pero sin firmar ni administrar series
        var codigosJefaturaOfi = new HashSet<string>
        {
            OPP.Acceder, OPP.OficioVer, OPP.OficioCrear, OPP.OficioEditar,
            OPP.OficioRevisar, OPP.OficioResponder, OPP.Exportar
        };
        await AsignarAsync(jefatura!, todos
            .Where(p => p.Modulo is "Asociados" or "TalentoHumano"
                        || p.Codigo == CorePermissions.AuditoriaVer
                        || (p.Modulo == "Compras" && codigosJefaturaCompras.Contains(p.Codigo))
                        || (p.Modulo == "Inventarios" && codigosJefaturaInv.Contains(p.Codigo))
                        || (p.Modulo == "Mantenimiento" && codigosJefaturaMant.Contains(p.Codigo))
                        || (p.Modulo == "Notificaciones" && codigosJefaturaNotif.Contains(p.Codigo))
                        || (p.Modulo == "Oficios" && codigosJefaturaOfi.Contains(p.Codigo)))
            .Select(p => p.Id));

        // Empleado: autoservicio (Ver en Asociados + TH self-service)
        var codigosEmpleado = new HashSet<string>
        {
            THP.Acceder, THP.EmpleadoVer, THP.DocumentoVer,
            THP.AusenciaVer, THP.AusenciaCrear, THP.SaldoVer,
            CPP.Acceder, CPP.RequisicionVer, CPP.RequisicionCrear,
            IPP.Acceder, IPP.ArticuloVer,
            NPP.Acceder, NPP.BandejaVer
        };        await AsignarAsync(empleado!, todos
            .Where(p => (p.Modulo == "Asociados" && p.Accion is "Ver" or "Acceder")
                        || codigosEmpleado.Contains(p.Codigo))
            .Select(p => p.Id));
    }

    private async Task AsignarAsync(ApplicationRole rol, IEnumerable<int> permisoIds)
    {
        var actuales = await db.RolesPermisos.Where(rp => rp.RolId == rol.Id).Select(rp => rp.PermisoId).ToListAsync();
        var nuevos = permisoIds.Except(actuales)
            .Select(pid => new RolPermiso { RolId = rol.Id, PermisoId = pid })
            .ToList();
        if (nuevos.Count > 0)
        {
            db.RolesPermisos.AddRange(nuevos);
            await db.SaveChangesAsync();
        }
    }

    private async Task SembrarAdminAsync()
    {
        var email = "admin@romapro.local";
        var admin = await users.FindByEmailAsync(email);

        if (admin is null)
        {
            // Credencial inicial: SOLO desde configuración (user-secrets / variable de entorno).
            // Sin fallback hardcodeado (CWE-798): en Production falta la clave = error fatal.
            var password = config["Semilla:AdminPassword"];
            if (string.IsNullOrWhiteSpace(password))
            {
                if (esProduccion)
                {
                    logger.LogError("Semilla:AdminPassword no está configurada y el entorno es Production. " +
                        "Configure la contraseña del admin antes de arrancar (user-secrets o variable de entorno).");
                    throw new InvalidOperationException("Semilla:AdminPassword es obligatoria en Production.");
                }
                logger.LogWarning("Semilla:AdminPassword no configurada; NO se crea el usuario admin. " +
                    "Configúrela y reinicie para crear el admin.");
                return;
            }
            admin = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true,
                NombreCompleto = "Administrador RomaPro", Activo = true,
                FechaCreacion = DateTime.UtcNow
            };
            var resultado = await users.CreateAsync(admin, password);
            if (!resultado.Succeeded)
            {
                logger.LogError("No se pudo crear el admin: {Errores}", string.Join("; ", resultado.Errors.Select(e => e.Description)));
                return;
            }
        }

        // Auto-reparación: asegurar que el admin SIEMPRE tenga el rol (runs previos pudieron fallar a medias)
        if (!await users.IsInRoleAsync(admin, "Administrador"))
            await users.AddToRoleAsync(admin, "Administrador");
    }



    private async Task SincronizarMenuAsync()
    {
        var existentes = await db.MenuItems.ToDictionaryAsync(m => (m.Modulo, m.Controlador, m.Accion));
        foreach (var modulo in modulos)
        {
            foreach (var item in modulo.ItemsMenu)
            {
                if (!existentes.ContainsKey((item.Modulo, item.Controlador, item.Accion)))
                {
                    db.MenuItems.Add(new MenuItem
                    {
                        Modulo = item.Modulo, Titulo = item.Titulo, Area = item.Area,
                        Controlador = item.Controlador, Accion = item.Accion,
                        IconoCss = item.IconoCss, Orden = item.Orden,
                        PermisoRequerido = item.PermisoRequerido, Activo = true
                    });
                }
            }
        }
        await db.SaveChangesAsync();
    }

    private async Task SembrarCatalogosAsociadosAsync()
    {
        // Tipos de asociado
        if (!await db.TiposAsociado.AnyAsync())
        {
            db.TiposAsociado.AddRange(
                new TipoAsociado { Nombre = "Proveedor", RequiereHomologacion = true },
                new TipoAsociado { Nombre = "Contratista", RequiereHomologacion = true },
                new TipoAsociado { Nombre = "Transportista", RequiereHomologacion = true },
                new TipoAsociado { Nombre = "Cliente", RequiereHomologacion = false },
                new TipoAsociado { Nombre = "Aliado", RequiereHomologacion = false });
            await db.SaveChangesAsync();
        }

        // Tipos de documento
        if (!await db.TiposDocumento.AnyAsync())
        {
            db.TiposDocumento.AddRange(
                new TipoDocumento { Nombre = "Acta de constitución", ExigeVencimiento = false },
                new TipoDocumento { Nombre = "Constancia de situación fiscal", ExigeVencimiento = true, VigenciaMesesDefecto = 12 },
                new TipoDocumento { Nombre = "Cédula/RIF/NIT", ExigeVencimiento = false },
                new TipoDocumento { Nombre = "Certificado de cumplimiento tributario", ExigeVencimiento = true, VigenciaMesesDefecto = 6 },
                new TipoDocumento { Nombre = "Certificado SSRMA", ExigeVencimiento = true, VigenciaMesesDefecto = 12 },
                new TipoDocumento { Nombre = "Póliza de seguro", ExigeVencimiento = true, VigenciaMesesDefecto = 12 },
                new TipoDocumento { Nombre = "Referencias comerciales", ExigeVencimiento = false },
                new TipoDocumento { Nombre = "Datos bancarios", ExigeVencimiento = false });
            await db.SaveChangesAsync();
        }

        // Plantilla de checklist para proveedores (y contratistas/transportistas)
        if (!await db.ChecklistPlantillas.AnyAsync())
        {
            var proveedor = await db.TiposAsociado.FirstAsync(t => t.Nombre == "Proveedor");
            var contratista = await db.TiposAsociado.FirstAsync(t => t.Nombre == "Contratista");
            var documentos = await db.TiposDocumento.ToDictionaryAsync(d => d.Nombre);

            foreach (var tipo in new[] { proveedor, contratista })
            {
                var plantilla = new ChecklistPlantilla { Nombre = $"Homologación {tipo.Nombre}", TipoAsociadoId = tipo.Id };
                plantilla.Items.Add(new ChecklistPlantillaItem { Descripcion = "Acta de constitución", Obligatorio = true, Orden = 1, TipoDocumentoId = documentos["Acta de constitución"].Id });
                plantilla.Items.Add(new ChecklistPlantillaItem { Descripcion = "Constancia de situación fiscal", Obligatorio = true, Orden = 2, TipoDocumentoId = documentos["Constancia de situación fiscal"].Id });
                plantilla.Items.Add(new ChecklistPlantillaItem { Descripcion = "Cédula/RIF/NIT", Obligatorio = true, Orden = 3, TipoDocumentoId = documentos["Cédula/RIF/NIT"].Id });
                plantilla.Items.Add(new ChecklistPlantillaItem { Descripcion = "Certificado de cumplimiento tributario", Obligatorio = true, Orden = 4, TipoDocumentoId = documentos["Certificado de cumplimiento tributario"].Id });
                plantilla.Items.Add(new ChecklistPlantillaItem { Descripcion = "Datos bancarios", Obligatorio = false, Orden = 5, TipoDocumentoId = documentos["Datos bancarios"].Id });
                plantilla.Items.Add(new ChecklistPlantillaItem { Descripcion = "Referencias comerciales", Obligatorio = false, Orden = 6, TipoDocumentoId = documentos["Referencias comerciales"].Id });
                db.ChecklistPlantillas.Add(plantilla);
            }
            await db.SaveChangesAsync();
        }
    }

    private async Task SembrarCatalogosTalentoHumanoAsync()
    {
        // Áreas
        if (!await db.Areas.AnyAsync())
        {
            db.Areas.AddRange(
                new Area { Nombre = "Recursos Humanos" },
                new Area { Nombre = "Administración" },
                new Area { Nombre = "Operaciones" },
                new Area { Nombre = "Comercial" });
            await db.SaveChangesAsync();
        }

        // Cargos
        if (!await db.Cargos.AnyAsync())
        {
            db.Cargos.AddRange(
                new Cargo { Nombre = "Asistente" },
                new Cargo { Nombre = "Analista" },
                new Cargo { Nombre = "Coordinador" },
                new Cargo { Nombre = "Jefe de Área" },
                new Cargo { Nombre = "Gerente" },
                new Cargo { Nombre = "Operario" });
            await db.SaveChangesAsync();
        }

        // Tipos de contrato
        if (!await db.TiposContrato.AnyAsync())
        {
            db.TiposContrato.AddRange(
                new TipoContrato { Nombre = "Indefinido", EsIndefinido = true },
                new TipoContrato { Nombre = "Plazo fijo" },
                new TipoContrato { Nombre = "Aprendizaje" },
                new TipoContrato { Nombre = "Consultoría" },
                new TipoContrato { Nombre = "Tiempo parcial" });
            await db.SaveChangesAsync();
        }

        // Tipos de documento del expediente
        if (!await db.TiposDocumentoEmpleado.AnyAsync())
        {
            db.TiposDocumentoEmpleado.AddRange(
                new TipoDocumentoEmpleado { Nombre = "Cédula/Pasaporte" },
                new TipoDocumentoEmpleado { Nombre = "Título universitario" },
                new TipoDocumentoEmpleado { Nombre = "Antecedentes penales" },
                new TipoDocumentoEmpleado { Nombre = "Certificado médico", ExigeVencimiento = true, VigenciaMesesDefecto = 12 },
                new TipoDocumentoEmpleado { Nombre = "Contrato firmado" },
                new TipoDocumentoEmpleado { Nombre = "Acuerdo de confidencialidad" },
                new TipoDocumentoEmpleado { Nombre = "Constancia de empleo anterior" });
            await db.SaveChangesAsync();
        }

        // Tipos de ausencia
        if (!await db.TiposAusencia.AnyAsync())
        {
            db.TiposAusencia.AddRange(
                new TipoAusencia { Nombre = "Vacaciones", DescuentaVacaciones = true, RequiereAprobacionJefatura = true },
                new TipoAusencia { Nombre = "Permiso con sueldo", RequiereAprobacionJefatura = true },
                new TipoAusencia { Nombre = "Permiso sin sueldo", RequiereAprobacionJefatura = true },
                new TipoAusencia { Nombre = "Licencia médica", RequiereAprobacionJefatura = true, RequiereDocumentoSoporte = true },
                new TipoAusencia { Nombre = "Licencia maternal/paterna", RequiereAprobacionJefatura = true },
                new TipoAusencia { Nombre = "Enfermedad", RequiereAprobacionJefatura = true },
                new TipoAusencia { Nombre = "Asuntos propios", RequiereAprobacionJefatura = true });
            await db.SaveChangesAsync();
        }

        // Configuración del módulo
        if (!await db.ConfiguracionesTalento.AnyAsync())
        {
            db.ConfiguracionesTalento.Add(new ConfiguracionTalento
            {
                Nombre = "Default",
                DiasVacacionesPorAno = 15,
                DiasAlertaVencimiento = 30
            });
            await db.SaveChangesAsync();
        }
    }

    private async Task SembrarCatalogosComprasAsync()
    {
        if (!await db.ConfiguracionesCompras.AnyAsync())
        {
            db.ConfiguracionesCompras.Add(new ConfiguracionCompras
            {
                Nombre = "Default",
                Nivel1HastaMonto = 1000m,
                Nivel2HastaMonto = 5000m
            });
            await db.SaveChangesAsync();
        }
    }

    private async Task SembrarCatalogosInventariosAsync()
    {
        if (!await db.ArticulosCategorias.AnyAsync())
        {
            db.ArticulosCategorias.AddRange(
                new ArticuloCategoria { Nombre = "Papeleria" },
                new ArticuloCategoria { Nombre = "Oficina" },
                new ArticuloCategoria { Nombre = "Limpieza" },
                new ArticuloCategoria { Nombre = "Herramientas" },
                new ArticuloCategoria { Nombre = "Consumibles" });
            await db.SaveChangesAsync();
        }

        if (!await db.UnidadesMedida.AnyAsync())
        {
            db.UnidadesMedida.AddRange(
                new UnidadMedida { Nombre = "Unidad" },
                new UnidadMedida { Nombre = "Caja" },
                new UnidadMedida { Nombre = "Docena" },
                new UnidadMedida { Nombre = "Kg" },
                new UnidadMedida { Nombre = "Litro" },
                new UnidadMedida { Nombre = "Metro" });
            await db.SaveChangesAsync();
        }

        if (!await db.Bodegas.AnyAsync())
        {
            var bodega = new Bodega
            {
                Nombre = "Bodega Principal",
                EsPrincipal = true
            };
            bodega.Ubicaciones.Add(new BodegaUbicacion { Codigo = "A-01-1", Pasillo = "A", Estante = "01", Nivel = "1" });
            bodega.Ubicaciones.Add(new BodegaUbicacion { Codigo = "A-01-2", Pasillo = "A", Estante = "01", Nivel = "2" });
            db.Bodegas.Add(bodega);
            await db.SaveChangesAsync();
        }
    }

    private async Task SembrarCatalogosMantenimientoAsync()
    {
        if (!await db.CategoriasActivo.AnyAsync())
        {
            db.CategoriasActivo.AddRange(
                new CategoriaActivo { Nombre = "Bomba" },
                new CategoriaActivo { Nombre = "Vehiculo" },
                new CategoriaActivo { Nombre = "Compresor" },
                new CategoriaActivo { Nombre = "Aire acondicionado" },
                new CategoriaActivo { Nombre = "Maquinaria" },
                new CategoriaActivo { Nombre = "Herramienta mayor" },
                new CategoriaActivo { Nombre = "Generador" },
                new CategoriaActivo { Nombre = "Otro" });
            await db.SaveChangesAsync();
        }
    }

    private async Task SembrarCatalogosOficiosAsync()
    {
        if (!await db.OficiosSeries.AnyAsync())
        {
            db.OficiosSeries.AddRange(
                new SerieOficio { Nombre = "Oficios generales", Prefijo = "OFI" },
                new SerieOficio { Nombre = "Comercio exterior", Prefijo = "COMEX" },
                new SerieOficio { Nombre = "Correspondencia recibida", Prefijo = "REC" });
            await db.SaveChangesAsync();
        }

        if (!await db.OficiosTipos.AnyAsync())
        {
            db.OficiosTipos.AddRange(
                new TipoOficio { Nombre = "Oficio" },
                new TipoOficio { Nombre = "Memorando" },
                new TipoOficio { Nombre = "Circular" },
                new TipoOficio { Nombre = "Solicitud" },
                new TipoOficio { Nombre = "Notificación" },
                new TipoOficio { Nombre = "Invitación" },
                new TipoOficio { Nombre = "Constancia" },
                new TipoOficio { Nombre = "Respuesta" },
                new TipoOficio { Nombre = "Otro" });
            await db.SaveChangesAsync();
        }
        else
        {
            // Asegurar los tipos base (bases ya seedeadas sin ellos)
            var nombresBase = new[] { "Oficio", "Memorando" };
            var existentes = await db.OficiosTipos.Select(t => t.Nombre).ToListAsync();
            var faltantes = nombresBase.Where(n => !existentes.Contains(n)).ToList();
            foreach (var nombre in faltantes)
                db.OficiosTipos.Add(new TipoOficio { Nombre = nombre });
            if (faltantes.Count > 0) await db.SaveChangesAsync();
        }
    }
}
