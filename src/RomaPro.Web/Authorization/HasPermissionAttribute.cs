using Microsoft.AspNetCore.Authorization;

namespace RomaPro.Web.Authorization;

/// <summary>
/// Autorización por permiso RBAC: [HasPermission("Asociados.Asociado.Ver")].
/// Genera políticas dinámicas "perm:{codigo}" resueltas por PermissionPolicyProvider.
/// La verificación es SIEMPRE server-side (handler consultando BD/cache), defensa
/// en profundidad incluso si el menú se oculta en el cliente.
/// </summary>
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public const string PrefijoPolitica = "perm:";
    public HasPermissionAttribute(string permiso) => Policy = PrefijoPolitica + permiso;
}
