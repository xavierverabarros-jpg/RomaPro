using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Compras;

/// <summary>Configuración del módulo Compras (una fila activa, Nombre = "Default").</summary>
public class ConfiguracionCompras : CatalogoBase
{
    public string Nombre { get; set; } = "Default";
    /// <summary>Tope aprobable por Nivel 1 (Jefatura). Nivel 3 = todo lo demás.</summary>
    public decimal Nivel1HastaMonto { get; set; }
    /// <summary>Tope aprobable por Nivel 2 (Gerencia).</summary>
    public decimal Nivel2HastaMonto { get; set; }
}
