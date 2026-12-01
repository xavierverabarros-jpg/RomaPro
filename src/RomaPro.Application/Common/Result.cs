namespace RomaPro.Application.Common;

/// <summary>Resultado de un caso de uso sin valor de retorno.</summary>
public class Result
{
    public bool Exito { get; protected init; }
    public string Error { get; protected init; } = string.Empty;

    public static Result Ok() => new() { Exito = true };
    public static Result Fallar(string error) => new() { Exito = false, Error = error };
}

public class Result<T> : Result
{
    public T? Valor { get; private init; }

    public static Result<T> Ok(T valor) => new() { Exito = true, Valor = valor };
    public static new Result<T> Fallar(string error) => new() { Exito = false, Error = error };
}

/// <summary>Paginación estándar para listados.</summary>
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int TotalRegistros { get; init; }
    public int Pagina { get; init; }
    public int TamanoPagina { get; init; }
    public int TotalPaginas => TamanoPagina <= 0 ? 0 : (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina);
}
