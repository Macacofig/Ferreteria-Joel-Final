namespace MicroServicioReportes.Aplicacion.Modelos;

/// <summary>
/// Estructura que coincide exactamente con ComprobanteVentaDto de MicroServicioVentas
/// para la deserialización del campo ComprobanteJson.
/// </summary>
public sealed class ComprobanteVentaData
{
    public VentaDto Venta { get; set; } = new();
    public string NombreCliente { get; set; } = string.Empty;
    public string CiCliente { get; set; } = string.Empty;
    public string NombreEmpleadoResponsable { get; set; } = string.Empty;
    public string? NombreEmpleadoAnulacion { get; set; }
    public List<LineaVentaDto> Lineas { get; set; } = new();
}

public sealed class VentaDto
{
    public int IdVenta { get; set; }
    public string CodigoVenta { get; set; } = string.Empty;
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

public sealed class LineaVentaDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal Precio { get; set; }
    public decimal Total { get; set; }
}

