namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Solicitud de registro de venta enviada por el frontend.</summary>
public sealed class SolicitudVenta
{
    public int IdCliente { get; set; }

    public string MetodoPago { get; set; } = string.Empty;

    public string EstadoPago { get; set; } = string.Empty;

    public List<SolicitudLinea> Lineas { get; set; } = new();
}

/// <summary>Línea solicitada: solo producto y cantidad, nunca el precio.</summary>
public sealed class SolicitudLinea
{
    public int IdProducto { get; set; }

    public int Cantidad { get; set; }
}

/// <summary>Solicitud de anulación con el motivo obligatorio.</summary>
public sealed class SolicitudAnulacion
{
    public int IdVenta { get; set; }

    public string Motivo { get; set; } = string.Empty;
}

/// <summary>Línea calculada por el backend a partir del catálogo de productos.</summary>
public sealed class LineaCalculada
{
    public int IdProducto { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Codigo { get; set; } = string.Empty;

    public string Unidad { get; set; } = string.Empty;

    public string Marca { get; set; } = string.Empty;

    public string Categoria { get; set; } = string.Empty;

    public int Cantidad { get; set; }

    public decimal Precio { get; set; }

    public decimal Total { get; set; }

    public int StockDisponible { get; set; }
}

/// <summary>Resultado de calcular líneas, subtotal, descuento y total.</summary>
public sealed class CalculoVenta
{
    public IReadOnlyList<LineaCalculada> Lineas { get; init; } = Array.Empty<LineaCalculada>();

    public decimal Subtotal { get; init; }

    public decimal Descuento { get; init; }

    public string DescuentoDetalle { get; init; } = string.Empty;

    public decimal Total { get; init; }
}

/// <summary>DTO de línea que consume el frontend (venta, detalle y comprobante).</summary>
public sealed class LineaVentaDto
{
    public string Nombre { get; set; } = string.Empty;

    public string Codigo { get; set; } = string.Empty;

    public string Unidad { get; set; } = string.Empty;

    public int Cantidad { get; set; }

    public decimal Precio { get; set; }

    public decimal Total { get; set; }
}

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

/// <summary>Fila del historial con el nombre del cliente.</summary>
public sealed class VentaListadoDto
{
    public VentaDto Venta { get; set; } = new();

    public string NombreCliente { get; set; } = string.Empty;
}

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

/// <summary>Comprobante de venta que se publica y se expone al frontend.</summary>
public sealed class ComprobanteVentaDto
{
    public VentaDto Venta { get; set; } = new();

    public string NombreCliente { get; set; } = string.Empty;

    public string CiCliente { get; set; } = string.Empty;

    public string NombreEmpleadoResponsable { get; set; } = string.Empty;

    public string? NombreEmpleadoAnulacion { get; set; }

    public List<LineaVentaDto> Lineas { get; set; } = new();
}

/// <summary>Resultado de registrar o anular, con la forma del frontend.</summary>
public sealed class ResultadoVentaDto
{
    public bool Exito { get; set; }

    public string Mensaje { get; set; } = string.Empty;

    public int Id { get; set; }

    public string Ci { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string? CodigoVenta { get; set; }

    public decimal MontoSubtotal { get; set; }

    public decimal MontoDescuento { get; set; }

    public string? DescuentoDetalle { get; set; }

    public decimal MontoTotal { get; set; }

    public List<LineaVentaDto> Detalles { get; set; } = new();

    public Dictionary<string, string> Errores { get; set; } = new();

    public static ResultadoVentaDto Fallo(string mensaje) =>
        new() { Exito = false, Mensaje = mensaje };
}

/// <summary>Respuesta de la previsualización de descuentos y totales.</summary>
public sealed class CalculoVentaDto
{
    public bool Exito { get; set; }

    public string Mensaje { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal Total { get; set; }

    public string? DescuentoDetalle { get; set; }

    public List<LineaVentaDto> Detalles { get; set; } = new();

    public Dictionary<string, string> Errores { get; set; } = new();
}
