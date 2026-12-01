using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Services;

/// <summary>Alertas consolidadas: contratos y documentos por vencer (ventana desde ConfiguracionTalento).</summary>
public class AlertaTalentoService(
    IEmpleadoRepository empleados,
    IContratoService contratos,
    IDocumentoEmpleadoService documentos,
    ICatalogoRepository<ConfiguracionTalento> configuraciones,
    TimeProvider time) : IAlertaTalentoService
{
    public async Task<IReadOnlyList<AlertaDto>> ObtenerAlertasAsync(int? dias = null)
    {
        var config = (await configuraciones.ListarAsync(c => !c.Anulado)).FirstOrDefault();
        var ventana = dias ?? config?.DiasAlertaVencimiento ?? 30;
        var hoy = time.GetUtcNow().UtcDateTime;

        var alertas = new List<AlertaDto>();

        foreach (var c in await contratos.PorVencerAsync(ventana))
        {
            var diasRestantes = c.FechaFin.HasValue ? (c.FechaFin.Value.Date - hoy.Date).Days : 0;
            alertas.Add(new AlertaDto("Contrato",
                $"Contrato {c.TipoContrato} por vencer",
                await BuscarNombreAsync(c.EmpleadoId), c.FechaFin, diasRestantes, c.Id, c.EmpleadoId,
                diasRestantes < 0));
        }

        foreach (var d in await documentos.PorVencerAsync(ventana))
        {
            var diasRestantes = d.FechaVencimiento.HasValue ? (d.FechaVencimiento.Value.Date - hoy.Date).Days : 0;
            alertas.Add(new AlertaDto("Documento",
                $"{d.TipoDocumento}: {d.NombreArchivo}",
                await BuscarNombreAsync(d.EmpleadoId), d.FechaVencimiento, diasRestantes, d.Id, d.EmpleadoId,
                d.EstaVencido));
        }

        return alertas.OrderBy(a => a.DiasRestantes).ToList();
    }

    /// <summary>Nombre del empleado para la alerta (los DTOs de contrato/documento no lo traen).</summary>
    private async Task<string> BuscarNombreAsync(Guid empleadoId)
    {
        var e = await empleados.ObtenerFichaAsync(empleadoId);
        return e?.NombreCompleto ?? "—";
    }
}
