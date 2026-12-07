namespace MicroServicioReportes.Dominio.Resultados;

public enum TipoError
{
    Ninguno,
    Validacion,
    NoEncontrado,
    Conflicto,
    Comunicacion,
    Persistencia,
    Saga
}

public class Result
{
    private static readonly IReadOnlyDictionary<string, string> SinErrores =
        new Dictionary<string, string>();

    protected Result(
        bool esExitoso,
        string error,
        string mensaje,
        TipoError tipoError,
        IReadOnlyDictionary<string, string>? erroresCampo)
    {
        EsExitoso = esExitoso;
        Error = error;
        Mensaje = mensaje;
        TipoError = tipoError;
        ErroresCampo = erroresCampo ?? SinErrores;
    }

    public bool EsExitoso { get; }

    public bool EsFallo => !EsExitoso;

    public string Error { get; }

    public string Mensaje { get; }

    public TipoError TipoError { get; }

    public IReadOnlyDictionary<string, string> ErroresCampo { get; }

    public static Result Ok() =>
        new(true, string.Empty, string.Empty, TipoError.Ninguno, null);

    public static Result OkConMensaje(string mensaje) =>
        new(true, string.Empty, mensaje, TipoError.Ninguno, null);

    public static Result Fallo(
        string error,
        TipoError tipoError = TipoError.Validacion,
        IReadOnlyDictionary<string, string>? erroresCampo = null) =>
        new(false, error, string.Empty, tipoError, erroresCampo);

    public static Result<T> Ok<T>(T valor) =>
        new(valor, true, string.Empty, string.Empty, TipoError.Ninguno, null);

    public static Result<T> OkConMensaje<T>(T valor, string mensaje) =>
        new(valor, true, string.Empty, mensaje, TipoError.Ninguno, null);

    public static Result<T> Fallo<T>(
        string error,
        TipoError tipoError = TipoError.Validacion,
        IReadOnlyDictionary<string, string>? erroresCampo = null) =>
        new(default, false, error, string.Empty, tipoError, erroresCampo);
}

public sealed class Result<T> : Result
{
    internal Result(
        T? valor,
        bool esExitoso,
        string error,
        string mensaje,
        TipoError tipoError,
        IReadOnlyDictionary<string, string>? erroresCampo)
        : base(esExitoso, error, mensaje, tipoError, erroresCampo)
    {
        Valor = valor;
    }

    public T? Valor { get; }
}
