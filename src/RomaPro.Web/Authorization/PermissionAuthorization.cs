using Microsoft.AspNetCore.Authorization;
using RomaPro.Application.Common.Interfaces;

namespace RomaPro.Web.Authorization;

/// <summary>Requisito que porta el código del permiso exigido.</summary>
public sealed class PermissionRequirement(string codigo) : IAuthorizationRequirement
{
    public string Codigo { get; } = codigo;
}

/// <summary>
/// Fallback policy provider: políticas "perm:{codigo}" se crean al vuelo;
/// el resto se delega al provider por defecto.
/// </summary>
public sealed class PermissionPolicyProvider(
    Microsoft.Extensions.Options.IOptions<AuthorizationOptions> opciones)
    : DefaultAuthorizationPolicyProvider(opciones)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(HasPermissionAttribute.PrefijoPolitica, StringComparison.OrdinalIgnoreCase))
        {
            var codigo = policyName[HasPermissionAttribute.PrefijoPolitica.Length..];
            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(codigo))
                .Build();
        }
        return await base.GetPolicyAsync(policyName);
    }
}

/// <summary>
/// Handler Zero Trust: consulta el permiso real en BD (via IPermissionChecker),
/// nunca desde claims de la cookie. Registro en log de seguridad si falla.
/// </summary>
public sealed class PermissionAuthorizationHandler(
    IPermissionChecker permisos,
    ICurrentUserService currentUser,
    ILogger<PermissionAuthorizationHandler> logger)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var usuarioId = currentUser.UsuarioId;
        if (usuarioId is null || !currentUser.Autenticado) return; // no autenticado → no satisface

        if (await permisos.TienePermisoAsync(usuarioId, requirement.Codigo))
        {
            context.Succeed(requirement);
        }
        else
        {
            // Bitácora de seguridad: acceso denegado con contexto
            logger.LogWarning("Acceso denegado: usuario {Usuario} ({Ip}) intentó {Permiso}",
                currentUser.UsuarioNombre, currentUser.Ip, requirement.Codigo);
        }
    }
}
