namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>Contexto completo de la venta que reciben las estrategias.</summary>
public sealed record ContextoDescuento(IReadOnlyList<LineaDescuento> Lineas)
{
    public decimal Subtotal => Math.Round(Lineas.Sum(l => l.Importe), 2);

    public int CantidadTotal => Lineas.Sum(l => l.Cantidad);
}
