namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Venta tal como la espera <c>VentaApi</c> del frontend.</summary>
public sealed class VentaDto
{
    public int IdVenta { get; set; }

    public string? CodigoVenta { get; set; }

    public string EstadoVenta { get; set; } = string.Empty;

    public int IdCliente { get; set; }

    public string MetodoPago { get; set; } = string.Empty;

    public string EstadoPago { get; set; } = string.Empty;

    public decimal MontoSubtotal { get; set; }

    public decimal MontoDescuento { get; set; }

    public string? DescuentoDetalle { get; set; }

    public decimal MontoTotal { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? FechaAnulacion { get; set; }

    public string? MotivoAnulacion { get; set; }
}
