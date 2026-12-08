namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Solicitud de registro de venta enviada por el frontend.</summary>
public sealed class SolicitudVenta
{
    public int IdCliente { get; set; }

    public string MetodoPago { get; set; } = string.Empty;

    public string EstadoPago { get; set; } = string.Empty;

    /// <summary>
    /// Clave idempotente generada por el frontend. Permite que un reintento de
    /// red o un doble clic devuelva el resultado ya registrado en vez de crear
    /// una segunda venta.
    /// </summary>
    public string? ClaveIdempotencia { get; set; }

    public List<SolicitudLinea> Lineas { get; set; } = new();
}
