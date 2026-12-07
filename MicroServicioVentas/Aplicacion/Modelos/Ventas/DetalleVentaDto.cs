namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Detalle completo de una venta para el modal de solo lectura.</summary>
public sealed class DetalleVentaDto
{
    public string? CodigoVenta { get; set; }

    public string EstadoVenta { get; set; } = string.Empty;

    public string MetodoPago { get; set; } = string.Empty;

    public string EstadoPago { get; set; } = string.Empty;

    public DateTime Fecha { get; set; }

    public decimal MontoSubtotal { get; set; }

    public decimal MontoDescuento { get; set; }

    public string? DescuentoDetalle { get; set; }

    public decimal Total { get; set; }

    public string? MotivoAnulacion { get; set; }

    public string NombreCliente { get; set; } = string.Empty;

    public string CiCliente { get; set; } = string.Empty;

    public string NombreEmpleadoResponsable { get; set; } = string.Empty;

    public string? NombreEmpleadoAnulacion { get; set; }

    public List<LineaVentaDto> Lineas { get; set; } = new();
}
