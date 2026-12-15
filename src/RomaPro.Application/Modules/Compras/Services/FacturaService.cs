using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Services;

/// <summary>
/// Facturas del proveedor contra OC. La conciliación compara el monto facturado contra
/// el monto de la OC (tolerancia configurable en ConfiguracionCompras en % del monto,
/// default 1%). El valorizado recibido se consulta para el detalle de la conciliación.
/// </summary>
public class FacturaService(
    IFacturaRepository facturas,
    IOrdenDeCompraRepository ordenes,
    IRecepcionRepository recepciones,
    IFileStorage storage,
    IRepository<FacturaOC> repoBase,
    ICatalogoRepository<ConfiguracionCompras> configuraciones,
    IUnitOfWork uow,
    TimeProvider time) : IFacturaService
{
    /// <summary>Tolerancia de conciliación como proporción del monto OC (1% = 0.01).</summary>
    private const decimal ToleranciaRelativa = 0.01m;

    public async Task<PagedResult<FacturaOCDto>> BuscarAsync(string? texto, string? estado, int pagina, int tamanoPagina)
    {
        var (items, total) = await facturas.BuscarAsync(texto, estado, pagina, tamanoPagina);
        return new PagedResult<FacturaOCDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<FacturaOCDto?> ObtenerAsync(Guid id)
    {
        var f = await facturas.ObtenerConDetallesAsync(id);
        return f is null ? null : Mapear(f);
    }

    public async Task<Result<FacturaOCDto>> RegistrarAsync(FacturaRegistrarInput input, Stream? archivo, string? nombreArchivo, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(input.OrdenCompraId);
        if (orden is null) return Result<FacturaOCDto>.Fallar("Orden de compra no encontrada.");
        if (orden.Estado is EstadoOrdenCompra.Anulada)
            return Result<FacturaOCDto>.Fallar("La orden está Anulada; no admite facturas.");

        var error = Validar(input);
        if (error != null) return Result<FacturaOCDto>.Fallar(error);

        if (await facturas.ExisteNumeroAsync(input.OrdenCompraId, input.NumeroFactura.Trim()))
            return Result<FacturaOCDto>.Fallar("Ya existe una factura con ese número para esta orden.");

        var factura = new FacturaOC
        {
            Codigo = await facturas.SiguienteCodigoAsync(),
            OrdenCompraId = input.OrdenCompraId,
            NumeroFactura = input.NumeroFactura.Trim(),
            FechaFactura = input.FechaFactura,
            MontoFacturado = input.MontoFacturado,
            CondicionPago = Truncar(input.CondicionPago, 100),
            Observaciones = Truncar(input.Observaciones, 1000),
            Estado = EstadoFacturaOC.Registrada
        };

        if (archivo != null)
        {
            try
            {
                var ruta = await storage.GuardarAsync(factura.Id, nombreArchivo!, archivo);
                factura.NombreArchivo = Sanitizar(nombreArchivo!);
                factura.RutaAlmacenada = ruta;
                factura.TamanoBytes = archivo.Length;
            }
            catch (InvalidOperationException ex) { return Result<FacturaOCDto>.Fallar(ex.Message); }
        }

        await facturas.AgregarAsync(factura);
        await uow.GuardarCambiosAsync();

        // Conciliación automática al registrar (modifica campos de la factura → persistir)
        await ConciliarInternoAsync(factura, orden, usuarioId);
        await uow.GuardarCambiosAsync();

        var ficha = await facturas.ObtenerConDetallesAsync(factura.Id);
        return Result<FacturaOCDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> AceptarDiscrepanciaAsync(Guid facturaId, string comentario, string usuarioId)
    {
        var factura = await facturas.ObtenerConDetallesAsync(facturaId);
        if (factura is null) return Result.Fallar("Factura no encontrada.");
        try { factura.AceptarDiscrepancia(comentario, usuarioId, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid facturaId, string motivo, string usuarioId)
    {
        var factura = await facturas.ObtenerConDetallesAsync(facturaId);
        if (factura is null) return Result.Fallar("Factura no encontrada.");
        try { factura.Anular(motivo, usuarioId, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        if (factura.RutaAlmacenada != null) storage.Eliminar(factura.RutaAlmacenada);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> RecalcularConciliacionAsync(Guid facturaId, string usuarioId)
    {
        var factura = await facturas.ObtenerConDetallesAsync(facturaId);
        if (factura is null) return Result.Fallar("Factura no encontrada.");
        if (!factura.EsViva()) return Result.Fallar("La factura está anulada.");

        var orden = factura.OrdenCompra;
        await ConciliarInternoAsync(factura, orden, usuarioId);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid facturaId)
    {
        var factura = await facturas.ObtenerConDetallesAsync(facturaId);
        if (factura?.RutaAlmacenada is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(factura.RutaAlmacenada);
        return (contenido, contentType, factura.NombreArchivo ?? "adjunto");
    }

    public async Task<(int Registradas, int Conciliadas, int EnDiscrepancia, decimal TotalFacturadoVivo, decimal TotalOCVivo)> ResumenAsync()
    {
        var (todas, _) = await facturas.BuscarAsync(null, null, 1, 1000);
        var vivas = todas.Where(f => f.EsViva()).ToList();
        return (
            vivas.Count(f => f.Estado == EstadoFacturaOC.Registrada),
            vivas.Count(f => f.Estado == EstadoFacturaOC.Conciliada),
            vivas.Count(f => f.Estado == EstadoFacturaOC.EnDiscrepancia),
            vivas.Sum(f => f.MontoFacturado),
            vivas.Select(f => f.OrdenCompra?.MontoTotal ?? 0m).Sum());
    }

    // ── conciliación ────────────────────────────────────────────────────────

    /// <summary>Conciliación automática: facturado vs monto OC (tolerancia relativa 1%).</summary>
    private async Task ConciliarInternoAsync(FacturaOC factura, OrdenDeCompra orden, string usuarioId)
    {
        var montoOC = orden.MontoTotal;
        // Valorizado recibido: suma (cantidad recibida acumulada × precio del ítem) si hay recepciones
        var historial = await recepciones.PorOrdenAsync(orden.Id);
        var montoRecibido = historial
            .SelectMany(r => r.Lineas)
            .Sum(l => Math.Round(l.CantidadRecibida * (l.CostoUnitarioReal ?? l.RequisicionItem.PrecioUnitarioEstimado), 2));

        try
        {
            factura.Conciliar(montoOC, Math.Round(montoRecibido, 2), montoOC * ToleranciaRelativa,
                usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException)
        {
            // Ya conciliada: se re-concilia desde el servicio Recalcular; aquí es transitorio al registrar
        }
    }

    private static string? Validar(FacturaRegistrarInput input)
    {
        if (string.IsNullOrWhiteSpace(input.NumeroFactura))
            return "El número de factura es obligatorio.";
        if (input.NumeroFactura.Trim().Length > 50)
            return "El número de factura no puede exceder 50 caracteres.";
        if (input.MontoFacturado <= 0)
            return "El monto facturado debe ser mayor que cero.";
        if (input.FechaFactura > DateTime.Today)
            return "La fecha de la factura no puede ser futura.";
        if (input.FechaFactura < DateTime.Today.AddYears(-3))
            return "La fecha de la factura no puede ser mayor a 3 años en el pasado.";
        return null;
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);

    private static string Sanitizar(string nombre)
    {
        var seguro = Path.GetFileName(nombre.Replace('\0', ' '));
        return seguro.Length > 260 ? seguro[..260] : seguro;
    }

    public static FacturaOCDto Mapear(FacturaOC f) => new(
        f.Id, f.Codigo, f.OrdenCompraId, f.OrdenCompra?.Codigo ?? "",
        f.OrdenCompra?.Asociado?.RazonSocial ?? "",
        f.NumeroFactura, f.FechaFactura, f.MontoFacturado, f.CondicionPago, f.Observaciones,
        f.Estado.ToString(), f.MontoOC, f.MontoRecibidoValorizado, f.Diferencia,
        f.ComentarioConciliacion, f.ConciliadaPor, f.ConciliadaFecha, f.MotivoAnulacion,
        f.NombreArchivo, f.TamanoBytes, f.FechaCreacion);
}
