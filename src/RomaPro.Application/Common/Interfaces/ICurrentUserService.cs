namespace RomaPro.Application.Common.Interfaces;

/// <summary>Contexto del usuario autenticado (implementado en Web desde HttpContext).</summary>
public interface ICurrentUserService
{
    string? UsuarioId { get; }
    string? UsuarioNombre { get; }
    string? Ip { get; }
    bool Autenticado { get; }
    /// <summary>Verifica server-side si el usuario tiene el permiso (nunca desde cookie).</summary>
    Task<bool> TienePermisoAsync(string codigoPermiso);
}

/// <summary>Verificación de permisos RBAC con cache, consultando RolPermiso en BD.</summary>
public interface IPermissionChecker
{
    Task<bool> TienePermisoAsync(string usuarioId, string codigoPermiso);
    void InvalidarCache();
}

/// <summary>Menú dinámico del shell filtrado por permisos del usuario autenticado.</summary>
public interface IMenuService
{
    Task<IReadOnlyList<MenuItemVm>> ObtenerMenuAsync();
}

/// <summary>ViewModel de entrada de menú para el shell.</summary>
public record MenuItemVm(int Id, string Modulo, string Titulo, string? Area, string Controlador, string Accion, string? IconoCss, IReadOnlyList<MenuItemVm> Hijos);

/// <summary>Almacenamiento seguro de archivos fuera de wwwroot.</summary>
public interface IFileStorage
{
    /// <summary>Guarda el stream con nombre GUID y extensión whitelisteada. Devuelve ruta relativa.</summary>
    Task<string> GuardarAsync(Guid carpeta, string nombreArchivoOriginal, Stream contenido);
    Task<(byte[] Contenido, string ContentType)> LeerAsync(string rutaRelativa);
    void Eliminar(string rutaRelativa);

    /// <summary>Repositorio documental: guarda por SHA-256 (content-addressed, idempotente). Devuelve ruta y hash.</summary>
    Task<(string RutaRelativa, string HashSha256)> GuardarPorHashAsync(Guid carpeta, byte[] contenido);
    /// <summary>Lee un archivo guardado por hash.</summary>
    Task<byte[]> LeerPorHashAsync(string rutaRelativa);
    /// <summary>SHA-256 del archivo físico en disco (verificación de integridad).</summary>
    Task<string> HashFisicoAsync(string rutaRelativa);
}
