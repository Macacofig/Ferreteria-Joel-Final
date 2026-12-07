namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Resultado de calcular líneas, subtotal, descuento y total.</summary>
public sealed class CalculoVenta
{
    public IReadOnlyList<LineaCalculada> Lineas { get; init; } = Array.Empty<LineaCalculada>();

    public decimal Subtotal { get; init; }

    public decimal Descuento { get; init; }

    public string DescuentoDetalle { get; init; } = string.Empty;

    public decimal Total { get; init; }
}
