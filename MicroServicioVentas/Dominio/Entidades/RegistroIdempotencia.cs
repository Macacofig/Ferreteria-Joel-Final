namespace MicroServicioVentas.Dominio.Entidades;

/// <summary>
/// Registro de la tabla técnica <c>idempotencia</c>. Además de la clave
/// procesada conserva el estado y la respuesta de la operación para que un
/// reintento del navegador reciba exactamente el mismo resultado.
/// </summary>
public sealed class RegistroIdempotencia
{
    public string Clave { get; set; } = string.Empty;

    public string TipoEvento { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;

    public string? Respuesta { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? FechaActualizacion { get; set; }
}
