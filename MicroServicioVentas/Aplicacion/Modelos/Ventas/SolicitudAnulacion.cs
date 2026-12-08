namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Solicitud de anulación con el motivo obligatorio.</summary>
public sealed class SolicitudAnulacion
{
    public int IdVenta { get; set; }

    public string Motivo { get; set; } = string.Empty;

    /// <summary>
    /// Clave idempotente generada por el frontend para evitar anulaciones
    /// duplicadas ante reintentos o doble clic.
    /// </summary>
    public string? ClaveIdempotencia { get; set; }
}
