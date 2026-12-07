namespace MicroServicioVentas.Aplicacion.Modelos;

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
