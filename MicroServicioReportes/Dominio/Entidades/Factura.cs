namespace MicroServicioReportes.Dominio.Entidades;

/// <summary>Representa una factura/comprobante generada por una venta.</summary>
public sealed class Factura
{
    public int IdFactura { get; set; }
    public int IdVenta { get; set; }
    public string CodigoVenta { get; set; } = string.Empty;
    public DateTime FechaGeneracion { get; set; }
    public string UsuarioGeneracion { get; set; } = string.Empty;

    // Datos de la Venta (desnormalizados para el reporte)
    public string NombreCliente { get; set; } = string.Empty;
    public string CiCliente { get; set; } = string.Empty;
    public string NombreEmpleadoResponsable { get; set; } = string.Empty;
    public string? NombreEmpleadoAnulacion { get; set; }
    
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public string? DescuentoDetalle { get; set; }
    public decimal Total { get; set; }
    public string MetodoPago { get; set; } = string.Empty;
    public string EstadoPago { get; set; } = string.Empty;

    public List<LineaFactura> Lineas { get; set; } = new();
}

/// <summary>Representa una línea de detalle en una factura.</summary>
public sealed class LineaFactura
{
    public int IdProducto { get; set; } // Asumiremos que el nombre/codigo es suficiente si no tenemos el ID en el DTO, pero el DTO de ventas no tiene el ID del producto, solo Nombre y Codigo.
    public string NombreProducto { get; set; } = string.Empty;
    public string CodigoProducto { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Total { get; set; }
}
