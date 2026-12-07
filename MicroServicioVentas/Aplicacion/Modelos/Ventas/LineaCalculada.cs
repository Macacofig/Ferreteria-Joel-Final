namespace MicroServicioVentas.Aplicacion.Modelos;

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
