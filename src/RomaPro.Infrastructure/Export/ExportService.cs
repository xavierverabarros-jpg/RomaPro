using ClosedXML.Excel;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace RomaPro.Infrastructure.Export;

/// <summary>Exportación de listados a Excel (ClosedXML) y fichas a PDF (QuestPDF).</summary>
public class ExportService(IAsociadoService asociados) : IExportService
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
}

public interface IExportService
{
    Task<byte[]> DirectorioExcelAsync(AsociadoFiltro filtro);
    Task<byte[]?> FichaPdfAsync(Guid asociadoId);
}
