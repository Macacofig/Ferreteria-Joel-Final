namespace MicroServicioVentas.Aplicacion.Modelos;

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
