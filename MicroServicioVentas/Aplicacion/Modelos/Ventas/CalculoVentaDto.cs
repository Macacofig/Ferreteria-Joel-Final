namespace MicroServicioVentas.Aplicacion.Modelos;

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
