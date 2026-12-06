namespace MicroServicioClientes.Aplicacion.Modelos;

/// <summary>Datos que envía el front para registrar o editar un contacto.</summary>
public sealed record ContactoSolicitud
{
    public string Nombre { get; init; } = string.Empty;

    public string? Cargo { get; init; }

    public string? Telefono { get; init; }

    public string? Correo { get; init; }

    /// <summary>
    /// Quita espacios al inicio y al final, colapsa los espacios internos a uno
    /// solo y convierte los textos vacíos opcionales en nulos.
    /// </summary>
    public ContactoSolicitud Normalizada() => this with
    {
        Nombre = Colapsar(Nombre ?? string.Empty),
        Cargo = Opcional(Cargo),
        Telefono = Opcional(Telefono),
        Correo = Opcional(Correo)
    };

    private static string? Opcional(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : Colapsar(texto);

    private static string Colapsar(string texto) =>
        string.Join(' ', texto.Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
