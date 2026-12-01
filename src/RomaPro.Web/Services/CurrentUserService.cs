using System.Security.Claims;
using RomaPro.Application.Common.Interfaces;

namespace RomaPro.Web.Services;

/// <summary>
/// Contexto del usuario desde HttpContext (fuente server-side de verdad).
/// No depende de IPermissionChecker para romper el ciclo DI con el interceptor de EF.
/// </summary>
public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public string? UsuarioId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
    public string? UsuarioNombre => Principal?.Identity?.Name;
    public string? Ip => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public bool Autenticado => Principal?.Identity?.IsAuthenticated ?? false;

    public async Task<bool> TienePermisoAsync(string codigoPermiso)
    {
        if (!Autenticado || UsuarioId is null) return false;
        var checker = accessor.HttpContext?.RequestServices.GetRequiredService<IPermissionChecker>();
        return checker is not null && await checker.TienePermisoAsync(UsuarioId, codigoPermiso);
    }
}
