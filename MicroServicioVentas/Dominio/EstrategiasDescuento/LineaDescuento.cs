namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>Línea que necesita una estrategia para evaluar sus condiciones.</summary>
public sealed record LineaDescuento(
    int IdProducto,
    string Nombre,
    string Marca,
    string Categoria,
    int Cantidad,
    decimal PrecioUnitario)
{
    public decimal Importe => Math.Round(PrecioUnitario * Cantidad, 2);
}
