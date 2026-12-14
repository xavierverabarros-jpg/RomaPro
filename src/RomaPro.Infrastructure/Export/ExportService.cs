using ClosedXML.Excel;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace RomaPro.Infrastructure.Export;

/// <summary>Exportación de listados a Excel (ClosedXML) y fichas a PDF (QuestPDF).</summary>
public class ExportService(
    IAsociadoService asociados,
    IEmpleadoService empleados,
    IRequisicionService requisiciones,
    IOrdenCompraService ordenesCompra,
    IMovimientoInventarioService movimientos,
    IKardexService kardex,
    IOrdenTrabajoService ordenesTrabajo,
    IIndicadoresService indicadores,
    IOficioService oficios,
    IKardexService kardexExport) : IExportService
{
    public async Task<byte[]> DirectorioExcelAsync(AsociadoFiltro filtro)
    {
        var resultado = await asociados.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Asociados");

        var encabezados = new[] { "Código", "Razón social", "Nombre comercial", "Identificación", "Tipos", "Estado", "Correo", "Teléfono", "Registro" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var a in resultado.Items)
        {
            ws.Cell(fila, 1).Value = a.Codigo;
            ws.Cell(fila, 2).Value = a.RazonSocial;
            ws.Cell(fila, 3).Value = a.NombreComercial ?? "";
            ws.Cell(fila, 4).Value = a.IdentificacionFiscal;
            ws.Cell(fila, 5).Value = string.Join(", ", a.Tipos);
            ws.Cell(fila, 6).Value = a.Estado;
            ws.Cell(fila, 7).Value = a.Email ?? "";
            ws.Cell(fila, 8).Value = a.Telefono ?? "";
            ws.Cell(fila, 9).Value = a.FechaRegistro.ToLocalTime().ToString("dd/MM/yyyy");
            fila++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]?> FichaPdfAsync(Guid asociadoId)
    {
        var a = await asociados.ObtenerAsync(asociadoId);
        if (a is null) return null;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, QuestPDF.Infrastructure.Unit.Centimetre);
                page.Header().Column(col =>
                {
                    col.Item().Text("RomaPro — Ficha de Asociado").FontSize(16).Bold();
                    col.Item().Text($"{a.Codigo} · {a.Estado}").FontSize(10).FontColor(Colors.Grey.Darken1);
                });
                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    col.Item().Text(a.RazonSocial).FontSize(14).Bold();
                    if (!string.IsNullOrEmpty(a.NombreComercial))
                        col.Item().Text(a.NombreComercial).FontSize(11);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.ConstantColumn(140); c.RelativeColumn(); });
                        Fila(t, "Identificación fiscal", a.IdentificacionFiscal);
                        Fila(t, "Tipo de persona", a.TipoPersona);
                        Fila(t, "Tipos", string.Join(", ", a.Tipos));
                        Fila(t, "Correo", a.Email ?? "—");
                        Fila(t, "Teléfono", a.Telefono ?? "—");
                        Fila(t, "Dirección", a.Direccion ?? "—");
                        Fila(t, "Ciudad / País", $"{a.Ciudad ?? "—"} / {a.Pais ?? "—"}");
                        Fila(t, "Fecha de registro", a.FechaRegistro.ToLocalTime().ToString("dd/MM/yyyy"));
                    });
                });
                page.Footer().AlignCenter().Text(txt =>
                {
                    txt.Span("Generado ").FontSize(8);
                    txt.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).FontSize(8);
                });
            });
        });
        return doc.GeneratePdf();
    }

    private static void Fila(QuestPDF.Fluent.TableDescriptor t, string etiqueta, string valor)
    {
        t.Cell().Text(etiqueta).SemiBold().FontSize(10);
        t.Cell().Text(valor).FontSize(10);
    }

    // ── Exportaciones por módulo (permisos Exportar definidos desde su iteración) ──

    /// <summary>TH: directorio de empleados (filtro igual al listado).</summary>
    public async Task<byte[]> EmpleadosExcelAsync(RomaPro.Application.Modules.TalentoHumano.Dtos.EmpleadoFiltro filtro)
    {
        var resultado = await empleados.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Empleados");

        var encabezados = new[] { "Código", "Nombres", "Apellidos", "Documento", "Área", "Cargo", "Jefe", "Ingreso", "Estado", "Teléfono", "Usuario" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var e in resultado.Items)
        {
            ws.Cell(fila, 1).Value = e.Codigo;
            ws.Cell(fila, 2).Value = e.Nombres;
            ws.Cell(fila, 3).Value = e.Apellidos;
            ws.Cell(fila, 4).Value = e.DocumentoIdentidad;
            ws.Cell(fila, 5).Value = e.Area;
            ws.Cell(fila, 6).Value = e.Cargo;
            ws.Cell(fila, 7).Value = e.JefeNombre ?? "";
            ws.Cell(fila, 8).Value = e.FechaIngreso.ToString("dd/MM/yyyy");
            ws.Cell(fila, 9).Value = e.Estado;
            ws.Cell(fila, 10).Value = e.Telefono ?? "";
            ws.Cell(fila, 11).Value = e.UsuarioEmail ?? "";
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Compras: requisiciones (reemplaza el CSV provisional).</summary>
    public async Task<byte[]> RequisicionesExcelAsync(RequisicionFiltro filtro)
    {
        var resultado = await requisiciones.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Requisiciones");

        var encabezados = new[] { "Código", "Área", "Solicitante", "Proveedor sugerido", "Monto total", "Estado", "Nivel actual", "Fecha requerida", "Justificación" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var r in resultado.Items)
        {
            ws.Cell(fila, 1).Value = r.Codigo;
            ws.Cell(fila, 2).Value = r.Area;
            ws.Cell(fila, 3).Value = r.SolicitantePor;
            ws.Cell(fila, 4).Value = r.ProveedorNombre ?? "";
            ws.Cell(fila, 5).Value = r.MontoTotal;
            ws.Cell(fila, 5).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(fila, 6).Value = r.Estado;
            ws.Cell(fila, 7).Value = r.NivelActual;
            ws.Cell(fila, 8).Value = r.FechaRequerida.ToString("dd/MM/yyyy");
            ws.Cell(fila, 9).Value = r.Justificacion;
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Compras: órdenes de compra.</summary>
    public async Task<byte[]> OrdenesCompraExcelAsync(RomaPro.Application.Modules.Compras.Dtos.OrdenFiltro filtro)
    {
        var resultado = await ordenesCompra.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("OrdenesCompra");

        var encabezados = new[] { "Código", "Requisición", "Proveedor", "Fecha orden", "Monto total", "Estado", "Enviada", "Recibida", "Motivo anulación" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var o in resultado.Items)
        {
            ws.Cell(fila, 1).Value = o.Codigo;
            ws.Cell(fila, 2).Value = o.RequisicionCodigo;
            ws.Cell(fila, 3).Value = o.ProveedorNombre;
            ws.Cell(fila, 4).Value = o.FechaOrden.ToString("dd/MM/yyyy");
            ws.Cell(fila, 5).Value = o.MontoTotal;
            ws.Cell(fila, 5).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(fila, 6).Value = o.Estado;
            ws.Cell(fila, 7).Value = o.EnviadaFecha?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(fila, 8).Value = o.RecibidaFecha?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(fila, 9).Value = o.MotivoAnulacion ?? "";
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Inventarios: movimientos con costo.</summary>
    public async Task<byte[]> MovimientosExcelAsync(MovimientoFiltro filtro)
    {
        var resultado = await movimientos.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Movimientos");

        var encabezados = new[] { "Código", "Tipo", "Artículo", "Bodega", "Bodega destino", "Cantidad", "Costo unitario", "Documento origen", "Registrado por", "Fecha" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var m in resultado.Items)
        {
            ws.Cell(fila, 1).Value = m.Codigo;
            ws.Cell(fila, 2).Value = m.Tipo;
            ws.Cell(fila, 3).Value = m.Articulo;
            ws.Cell(fila, 4).Value = m.Bodega;
            ws.Cell(fila, 5).Value = m.BodegaDestino ?? "";
            ws.Cell(fila, 6).Value = m.Cantidad;
            ws.Cell(fila, 6).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(fila, 7).Value = m.CostoUnitario ?? 0;
            ws.Cell(fila, 7).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(fila, 8).Value = m.DocumentoOrigen ?? "";
            ws.Cell(fila, 9).Value = m.RegistradoPor;
            ws.Cell(fila, 10).Value = m.Fecha.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Inventarios: stock valorizado por artículo y bodega (xlsx real).</summary>
    public async Task<byte[]> StockExcelAsync(Guid? bodegaId)
    {
        var filas = await kardexExport.FilasStockAsync(bodegaId);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Stock");

        var encabezados = new[] { "Código", "Artículo", "Unidad", "Bodega", "Stock", "CPP", "Valorizado" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var f in filas)
        {
            ws.Cell(fila, 1).Value = f.Codigo;
            ws.Cell(fila, 2).Value = f.Articulo;
            ws.Cell(fila, 3).Value = f.UnidadMedida;
            ws.Cell(fila, 4).Value = f.Bodega ?? "";
            ws.Cell(fila, 5).Value = f.Stock;
            ws.Cell(fila, 5).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(fila, 6).Value = f.CostoPromedio;
            ws.Cell(fila, 6).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(fila, 7).Value = f.Valorizado;
            ws.Cell(fila, 7).Style.NumberFormat.Format = "#,##0.00";
            fila++;
        }
        // Total general de valorizado
        ws.Cell(fila, 6).Value = "Total:";
        ws.Cell(fila, 6).Style.Font.Bold = true;
        ws.Cell(fila, 7).Value = filas.Sum(f => f.Valorizado);
        ws.Cell(fila, 7).Style.Font.Bold = true;
        ws.Cell(fila, 7).Style.NumberFormat.Format = "#,##0.00";
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Mantenimiento: órdenes de trabajo con costos.</summary>
    public async Task<byte[]> OrdenesTrabajoExcelAsync(RomaPro.Application.Modules.Mantenimiento.Dtos.OrdenFiltro filtro)
    {
        var resultado = await ordenesTrabajo.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("OrdenesTrabajo");

        var encabezados = new[] { "Código", "Activo", "Tipo", "Título", "Prioridad", "Estado", "Técnico", "Programada", "Completada", "Horas", "Costo externo", "Costo repuestos", "Costo total" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var o in resultado.Items)
        {
            ws.Cell(fila, 1).Value = o.Codigo;
            ws.Cell(fila, 2).Value = $"{o.ActivoCodigo} — {o.ActivoNombre}";
            ws.Cell(fila, 3).Value = o.Tipo;
            ws.Cell(fila, 4).Value = o.Titulo;
            ws.Cell(fila, 5).Value = o.Prioridad;
            ws.Cell(fila, 6).Value = o.Estado;
            ws.Cell(fila, 7).Value = o.Tecnico ?? "";
            ws.Cell(fila, 8).Value = o.FechaProgramada?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(fila, 9).Value = o.CompletadaFecha?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(fila, 10).Value = o.HorasTrabajo;
            ws.Cell(fila, 11).Value = o.CostoExterno;
            ws.Cell(fila, 12).Value = o.CostoRepuestos;
            ws.Cell(fila, 13).Value = o.CostoExterno + o.CostoRepuestos;
            for (var c = 10; c <= 13; c++) ws.Cell(fila, c).Style.NumberFormat.Format = "#,##0.00";
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Mantenimiento: costos acumulados por activo en un rango.</summary>
    public async Task<byte[]> CostosActivoExcelAsync(DateTime desde, DateTime hasta)
    {
        var lista = await indicadores.CostosPorActivoAsync(desde, hasta);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Costos por activo");

        var encabezados = new[] { "Código", "Activo", "OTs completadas", "Horas", "Costo repuestos", "Costo externo", "Costo total" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var c in lista)
        {
            ws.Cell(fila, 1).Value = c.Codigo;
            ws.Cell(fila, 2).Value = c.Nombre;
            ws.Cell(fila, 3).Value = c.OrdenesCompletadas;
            ws.Cell(fila, 4).Value = c.HorasTotales;
            ws.Cell(fila, 5).Value = c.CostoRepuestos;
            ws.Cell(fila, 6).Value = c.CostoExterno;
            ws.Cell(fila, 7).Value = c.CostoTotal;
            for (var col = 4; col <= 7; col++) ws.Cell(fila, col).Style.NumberFormat.Format = "#,##0.00";
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    /// <summary>Oficios: listado con plazo y estado de respuesta.</summary>
    public async Task<byte[]> OficiosExcelAsync(OficioFiltro filtro)
    {
        var resultado = await oficios.BuscarAsync(filtro, 1, 5000);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Oficios");

        var encabezados = new[] { "Código", "Serie", "Tipo", "Dirección", "Estado", "Asunto", "Destinatario", "Fecha", "Responsable respuesta", "Plazo", "Respondida" };
        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];
        ws.Row(1).Style.Font.Bold = true;

        var fila = 2;
        foreach (var o in resultado.Items)
        {
            ws.Cell(fila, 1).Value = o.Codigo;
            ws.Cell(fila, 2).Value = o.Serie;
            ws.Cell(fila, 3).Value = o.Tipo;
            ws.Cell(fila, 4).Value = o.Direccion;
            ws.Cell(fila, 5).Value = o.Estado;
            ws.Cell(fila, 6).Value = o.Asunto;
            ws.Cell(fila, 7).Value = o.Destinatario;
            ws.Cell(fila, 8).Value = o.FechaOficio.ToString("dd/MM/yyyy");
            ws.Cell(fila, 9).Value = o.ResponsableRespuesta ?? "";
            ws.Cell(fila, 10).Value = o.PlazoRespuesta?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(fila, 11).Value = o.RespondidaFecha?.ToString("dd/MM/yyyy") ?? "";
            fila++;
        }
        ws.Columns().AdjustToContents();
        return await GuardarAsync(wb);
    }

    private static async Task<byte[]> GuardarAsync(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return await Task.FromResult(ms.ToArray());
    }
}

public interface IExportService
{
    Task<byte[]> DirectorioExcelAsync(AsociadoFiltro filtro);
    Task<byte[]?> FichaPdfAsync(Guid asociadoId);
    Task<byte[]> EmpleadosExcelAsync(RomaPro.Application.Modules.TalentoHumano.Dtos.EmpleadoFiltro filtro);
    Task<byte[]> RequisicionesExcelAsync(RequisicionFiltro filtro);
    Task<byte[]> OrdenesCompraExcelAsync(RomaPro.Application.Modules.Compras.Dtos.OrdenFiltro filtro);
    Task<byte[]> MovimientosExcelAsync(MovimientoFiltro filtro);
    Task<byte[]> StockExcelAsync(Guid? bodegaId);
    Task<byte[]> OrdenesTrabajoExcelAsync(RomaPro.Application.Modules.Mantenimiento.Dtos.OrdenFiltro filtro);
    Task<byte[]> CostosActivoExcelAsync(DateTime desde, DateTime hasta);
    Task<byte[]> OficiosExcelAsync(OficioFiltro filtro);
}
