using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.Compras.Services;

/// <summary>
/// Requisiciones con aprobación multinivel por montos. IDOR server-side:
/// el área y solicitante se resuelven del usuario; el nivel del aprobador se
/// valida contra IPermissionChecker (nunca desde el cliente).
/// </summary>
public class RequisicionService(
    IRequisicionRepository requisiciones,
    IOrdenDeCompraRepository ordenes,
    IEmpleadoRepository empleados,
    IAsociadoRepository asociados,
    ICatalogoRepository<ConfiguracionCompras> configuraciones,
    ICatalogoRepository<TipoAsociado> tiposAsociado,
    IRepository<Requisicion> repoBase,
    IRepository<RequisicionItem> repoItems,
    IPermissionChecker permisos,
    IFileStorage storage,
    INotificacionDispatcher notificaciones,
    IUnitOfWork uow,
    TimeProvider time) : IRequisicionService
{
    public async Task<PagedResult<RequisicionDto>> BuscarAsync(RequisicionFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await requisiciones.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<RequisicionDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<RequisicionDto?> ObtenerAsync(Guid id)
    {
        var r = await requisiciones.ObtenerConDetallesAsync(id);
        return r is null ? null : Mapear(r);
    }

    public async Task<PagedResult<RequisicionDto>> MisSolicitudesAsync(string usuarioId, int pagina, int tamanoPagina)
    {
        var (items, total) = await requisiciones.BuscarPorSolicitanteAsync(usuarioId, pagina, tamanoPagina);
        return new PagedResult<RequisicionDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<Result<RequisicionDto>> CrearAsync(string usuarioId, RequisicionInput input, bool enviarDirecto)
    {
        // El solicitante se resuelve del usuario autenticado (nunca del input)
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (empleado is null)
            return Result<RequisicionDto>.Fallar("Su usuario no tiene expediente de empleado vinculado; no puede crear requisiciones.");
        if (empleado.Estado != EstadoEmpleado.Activo)
            return Result<RequisicionDto>.Fallar("Solo los empleados Activos pueden crear requisiciones.");

        var error = Validar(input);
        if (error != null) return Result<RequisicionDto>.Fallar(error);

        if (input.AsociadoId.HasValue)
        {
            var errorProv = await ValidarProveedorActivoAsync(input.AsociadoId.Value);
            if (errorProv != null) return Result<RequisicionDto>.Fallar(errorProv);
        }

        var requisicion = new Requisicion
        {
            Codigo = await requisiciones.SiguienteCodigoAsync(),
            AreaId = empleado.AreaId,                      // área del empleado, no del input
            AsociadoId = input.AsociadoId,
            SolicitantePor = empleado.NombreCompleto,
            SolicitanteUsuarioId = usuarioId,
            FechaRequerida = input.FechaRequerida,
            Justificacion = input.Justificacion.Trim(),
            Estado = EstadoRequisicion.Borrador
        };
        foreach (var (item, idx) in input.Items.Select((i, idx) => (i, idx)))
        {
            requisicion.Items.Add(new RequisicionItem
            {
                Descripcion = item.Descripcion.Trim(),
                Cantidad = item.Cantidad,
                PrecioUnitarioEstimado = item.PrecioUnitarioEstimado,
                ArticuloId = item.ArticuloId,
                Orden = idx + 1
            });
        }
        requisicion.RecalcularMonto();

        if (enviarDirecto)
        {
            var (nivel, errorNivel) = await CalcularNivelAsync(requisicion.MontoTotal);
            if (errorNivel != null) return Result<RequisicionDto>.Fallar(errorNivel);
            requisicion.Enviar(nivel);
            await NotificarNivelAsync(requisicion);
        }

        await repoBase.AgregarAsync(requisicion);
        await uow.GuardarCambiosAsync();
        var ficha = await requisiciones.ObtenerConDetallesAsync(requisicion.Id);
        return Result<RequisicionDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result<RequisicionDto>> EditarAsync(Guid id, string usuarioId, RequisicionInput input)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result<RequisicionDto>.Fallar("Requisición no encontrada.");
        if (requisicion.SolicitanteUsuarioId != usuarioId)
            return Result<RequisicionDto>.Fallar("Solo el solicitante puede editar su requisición.");
        if (!requisicion.EsEditable())
            return Result<RequisicionDto>.Fallar("Solo las requisiciones en Borrador pueden editarse.");

        var error = Validar(input);
        if (error != null) return Result<RequisicionDto>.Fallar(error);

        if (input.AsociadoId.HasValue)
        {
            var errorProv = await ValidarProveedorActivoAsync(input.AsociadoId.Value);
            if (errorProv != null) return Result<RequisicionDto>.Fallar(errorProv);
        }

        // Líneas hijas: borrado físico (sin valor de auditoría propio)
        var itemsViejos = await repoItems.ListarAsync(i => i.RequisicionId == id);
        foreach (var viejo in itemsViejos) repoItems.EliminarFisico(viejo);

        requisicion.AsociadoId = input.AsociadoId;
        requisicion.FechaRequerida = input.FechaRequerida;
        requisicion.Justificacion = input.Justificacion.Trim();
        foreach (var (item, idx) in input.Items.Select((i, idx) => (i, idx)))
        {
            requisicion.Items.Add(new RequisicionItem
            {
                Descripcion = item.Descripcion.Trim(),
                Cantidad = item.Cantidad,
                PrecioUnitarioEstimado = item.PrecioUnitarioEstimado,
                ArticuloId = item.ArticuloId,
                Orden = idx + 1
            });
        }
        requisicion.RecalcularMonto();
        await uow.GuardarCambiosAsync();
        var ficha = await requisiciones.ObtenerConDetallesAsync(id);
        return Result<RequisicionDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> EnviarAsync(Guid id, string usuarioId)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result.Fallar("Requisición no encontrada.");
        if (requisicion.SolicitanteUsuarioId != usuarioId)
            return Result.Fallar("Solo el solicitante puede enviar su requisición.");

        var (nivel, error) = await CalcularNivelAsync(requisicion.MontoTotal);
        if (error != null) return Result.Fallar(error);
        try
        {
            requisicion.Enviar(nivel);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await NotificarNivelAsync(requisicion);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CancelarAsync(Guid id, string usuarioId)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result.Fallar("Requisición no encontrada.");
        if (requisicion.SolicitanteUsuarioId != usuarioId)
            return Result.Fallar("Solo el solicitante puede cancelar su requisición.");
        try
        {
            requisicion.Cancelar(time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AdjuntarAsync(Guid id, string usuarioId, string nombreArchivo, Stream contenido)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result.Fallar("Requisición no encontrada.");
        if (requisicion.SolicitanteUsuarioId != usuarioId)
            return Result.Fallar("Solo el solicitante puede adjuntar archivos.");
        if (!requisicion.EsEditable())
            return Result.Fallar("Solo las requisiciones en Borrador aceptan adjuntos.");

        try
        {
            var ruta = await storage.GuardarAsync(id, nombreArchivo, contenido);
            // Eliminar adjunto previo si lo había
            if (requisicion.RutaAlmacenada != null) storage.Eliminar(requisicion.RutaAlmacenada);
            requisicion.NombreArchivo = Sanitizar(nombreArchivo);
            requisicion.RutaAlmacenada = ruta;
            requisicion.TamanoBytes = contenido.Length;
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> EliminarAdjuntoAsync(Guid id, string usuarioId)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result.Fallar("Requisición no encontrada.");
        if (requisicion.SolicitanteUsuarioId != usuarioId)
            return Result.Fallar("Solo el solicitante puede eliminar el adjunto.");
        if (requisicion.RutaAlmacenada is null) return Result.Fallar("La requisición no tiene adjunto.");
        storage.Eliminar(requisicion.RutaAlmacenada);
        requisicion.NombreArchivo = null;
        requisicion.RutaAlmacenada = null;
        requisicion.TamanoBytes = 0;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid id)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion?.RutaAlmacenada is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(requisicion.RutaAlmacenada);
        return (contenido, contentType, requisicion.NombreArchivo ?? "adjunto");
    }

    public async Task<IReadOnlyList<RequisicionDto>> PendientesDeMisNivelesAsync(string usuarioId)
    {
        var resultado = new List<Requisicion>();
        for (var nivel = 1; nivel <= 3; nivel++)
        {
            var codigo = nivel switch
            {
                1 => ComprasPermissions.AprobarNivel1,
                2 => ComprasPermissions.AprobarNivel2,
                _ => ComprasPermissions.AprobarNivel3
            };
            if (await permisos.TienePermisoAsync(usuarioId, codigo))
                resultado.AddRange(await requisiciones.PendientesDeNivelAsync(nivel));
        }
        return resultado
            .DistinctBy(r => r.Id)
            .OrderBy(r => r.FechaRequerida)
            .Select(Mapear)
            .ToList();
    }

    public async Task<Result> AprobarAsync(Guid id, string usuarioId)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result.Fallar("Requisición no encontrada.");

        var nivel = requisicion.NivelActual;
        var codigo = nivel switch
        {
            1 => ComprasPermissions.AprobarNivel1,
            2 => ComprasPermissions.AprobarNivel2,
            _ => ComprasPermissions.AprobarNivel3
        };
        if (!await permisos.TienePermisoAsync(usuarioId, codigo))
            return Result.Fallar("Su rol no corresponde al nivel de aprobación actual de esta requisición.");

        try
        {
            requisicion.AprobarNivel(nivel, usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        if (requisicion.Estado == EstadoRequisicion.Aprobada)
        {
            await notificaciones.NotificarAsync(requisicion.SolicitanteUsuarioId, TipoDto.Aprobacion,
                $"Requisición {requisicion.Codigo} aprobada",
                "Su requisición fue aprobada y puede emitirse la orden de compra.",
                $"/Compras/MisRequisiciones");
        }
        else
        {
            await NotificarNivelAsync(requisicion);
        }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> RechazarAsync(Guid id, string usuarioId, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return Result.Fallar("El motivo del rechazo es obligatorio.");

        var requisicion = await requisiciones.ObtenerConDetallesAsync(id);
        if (requisicion is null) return Result.Fallar("Requisición no encontrada.");

        var nivel = requisicion.Estado == EstadoRequisicion.Pendiente ? requisicion.NivelActual : requisicion.NivelActual - 1;
        var codigo = nivel switch
        {
            1 => ComprasPermissions.AprobarNivel1,
            2 => ComprasPermissions.AprobarNivel2,
            _ => ComprasPermissions.AprobarNivel3
        };
        if (!await permisos.TienePermisoAsync(usuarioId, codigo))
            return Result.Fallar("Su rol no corresponde al nivel de aprobación actual de esta requisición.");

        try
        {
            requisicion.Rechazar(nivel, motivo, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        await notificaciones.NotificarAsync(requisicion.SolicitanteUsuarioId, TipoDto.Rechazo,
            $"Requisición {requisicion.Codigo} rechazada",
            $"Nivel {requisicion.RechazadaEnNivel}: {motivo}",
            "/Compras/MisRequisiciones");
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    // ── helpers compartidos ─────────────────────────────────

    // ── notificaciones (fail-soft) ──────────────────────────────────────────

    /// <summary>Avisa a los usuarios con permiso del nivel actual que hay una requisición esperando su aprobación.</summary>
    private async Task NotificarNivelAsync(Requisicion requisicion)
    {
        var codigo = requisicion.NivelActual switch
        {
            1 => ComprasPermissions.AprobarNivel1,
            2 => ComprasPermissions.AprobarNivel2,
            _ => ComprasPermissions.AprobarNivel3
        };
        await notificaciones.NotificarConPermisoAsync(codigo, TipoDto.Aprobacion,
            $"Requisición {requisicion.Codigo} pendiente de aprobación (nivel {requisicion.NivelActual})",
            $"{requisicion.SolicitantePor} — {requisicion.MontoTotal:N2}",
            "/Compras/Aprobaciones/Pendientes");
    }

    /// <summary>Nivel según montos configurados: ≤N1→1, ≤N2→2, resto→3.</summary>
    private async Task<(int Nivel, string? Error)> CalcularNivelAsync(decimal monto)
    {        var config = (await configuraciones.ListarAsync(c => !c.Anulado)).FirstOrDefault();
        if (config is null)
            return (0, "Configuración de compras no definida. Contacte al administrador.");
        if (config.Nivel1HastaMonto >= config.Nivel2HastaMonto)
            return (0, "La configuración de niveles de aprobación es inválida.");
        var nivel = monto <= config.Nivel1HastaMonto ? 1
                  : monto <= config.Nivel2HastaMonto ? 2
                  : 3;
        return (nivel, null);
    }

    private async Task<string?> ValidarProveedorActivoAsync(Guid asociadoId)
    {
        var asociado = await asociados.ObtenerFichaAsync(asociadoId);
        if (asociado is null) return "El proveedor indicado no existe.";
        if (asociado.Estado != EstadoAsociado.Activo)
            return $"El proveedor '{asociado.RazonSocial}' no está Activo.";
        var tipoProveedor = (await tiposAsociado.ListarAsync(t => t.Nombre == "Proveedor" && !t.Anulado)).FirstOrDefault();
        if (tipoProveedor is null) return "El catálogo de proveedores no está configurado.";
        var esProveedor = asociado.Tipos.Any(t => t.TipoAsociadoId == tipoProveedor.Id);
        if (!esProveedor) return $"'{asociado.RazonSocial}' no está clasificado como Proveedor.";
        return null;
    }

    private static string? Validar(RequisicionInput input)
    {
        if (input.Justificacion.Trim().Length < 20)
            return "La justificación debe tener al menos 20 caracteres.";
        if (input.Justificacion.Trim().Length > 1000)
            return "La justificación no puede exceder 1000 caracteres.";
        if (input.Items.Count == 0)
            return "La requisición debe tener al menos un ítem.";
        if (input.Items.Any(i => string.IsNullOrWhiteSpace(i.Descripcion)))
            return "Todos los ítems deben tener descripción.";
        if (input.Items.Any(i => i.Cantidad <= 0))
            return "Las cantidades deben ser mayores que cero.";
        if (input.Items.Any(i => i.PrecioUnitarioEstimado < 0))
            return "Los precios estimados no pueden ser negativos.";
        if (input.FechaRequerida < DateTime.Today)
            return "La fecha requerida no puede ser pasada.";
        return null;
    }

    private static string Sanitizar(string nombre)
    {
        var seguro = Path.GetFileName(nombre.Replace('\0', ' '));
        return seguro.Length > 260 ? seguro[..260] : seguro;
    }

    public static RequisicionDto Mapear(Requisicion r) => new(
        r.Id, r.Codigo, r.AreaId, r.Area?.Nombre ?? "",
        r.AsociadoId, r.Asociado?.RazonSocial, r.SolicitantePor, r.SolicitanteUsuarioId,
        r.FechaRequerida, r.Justificacion, r.MontoTotal, r.Estado.ToString(),
        r.NivelActual, r.RechazadaEnNivel, r.MotivoRechazo,
        r.NombreArchivo, r.TamanoBytes,
        r.AprobadaPorNivel1Por, r.AprobadaPorNivel1Fecha,
        r.AprobadaPorNivel2Por, r.AprobadaPorNivel2Fecha,
        r.AprobadaPorNivel3Por, r.AprobadaPorNivel3Fecha,
        r.Items.OrderBy(i => i.Orden).Select(i => new RequisicionItemDto(
            i.Id, i.Descripcion, i.Cantidad, i.PrecioUnitarioEstimado, i.Subtotal, i.Orden)).ToList());
}
