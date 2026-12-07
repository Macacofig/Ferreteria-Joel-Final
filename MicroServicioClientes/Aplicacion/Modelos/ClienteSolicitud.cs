namespace MicroServicioClientes.Aplicacion.Modelos;

/// <summary>Datos que envía el front para registrar o editar un cliente.</summary>
public sealed record ClienteSolicitud
{
    /// <summary>Número de cédula de identidad (solo dígitos). Obligatorio.</summary>
    public int? Ci { get; init; }

    /// <summary>Extensión de la cédula (por ejemplo LP, CB). Opcional.</summary>
    public string? Extension { get; init; }

    public string Nombre { get; init; } = string.Empty;

    public string Apellido { get; init; } = string.Empty;

    public string? Correo { get; init; }

    public string? Telefono { get; init; }

    public string? Direccion { get; init; }

    /// <summary>
    /// Quita espacios al inicio y al final, colapsa los espacios internos a uno
    /// solo y convierte los textos vacíos opcionales en nulos.
    /// </summary>
    public ClienteSolicitud Normalizada() => this with
    {
        Ci = Ci is > 0 ? Ci : null,
        Extension = Opcional(Extension)?.ToUpperInvariant(),
        Nombre = Obligatorio(Nombre),
        Apellido = Obligatorio(Apellido),
        Correo = Opcional(Correo),
        Telefono = Opcional(Telefono),
        Direccion = Opcional(Direccion)
    };

    private static string Obligatorio(string? texto) =>
        Colapsar(texto ?? string.Empty);

    private static string? Opcional(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : Colapsar(texto);

    private static string Colapsar(string texto) =>
        string.Join(' ', texto.Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
