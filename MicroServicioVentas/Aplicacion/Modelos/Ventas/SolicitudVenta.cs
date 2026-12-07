namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Solicitud de registro de venta enviada por el frontend.</summary>
public sealed class SolicitudVenta
{
    public int IdCliente { get; set; }

    public string MetodoPago { get; set; } = string.Empty;

    public string EstadoPago { get; set; } = string.Empty;

    public List<SolicitudLinea> Lineas { get; set; } = new();
}
