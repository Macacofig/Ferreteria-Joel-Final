namespace MicroServicioVentas.Aplicacion.Modelos;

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
