namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>
/// Forma JSON que publica MicroServicioProductos en buscar/catálogo/{id}.
/// Ventas la traduce a su propio modelo de integración.
/// Soporta ambos formatos: el detallado (IdProducto/CantidadStock/...) y
/// el compacto de buscar/catálogo (id/stock/precio/unidad/marca/categoria).
/// </summary>
public sealed class ProductoApiIntegracion
{
    public int IdProducto { get; set; }
    public int Id { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? MarcaNombre { get; set; }
    public string? Marca { get; set; }

    public string? CategoriaNombre { get; set; }
    public string? Categoria { get; set; }

    public string UnidadMedida { get; set; } = string.Empty;
    public string? Unidad { get; set; }

    public decimal PrecioVenta { get; set; }
    public decimal Precio { get; set; }

    public int CantidadStock { get; set; }
    public int Stock { get; set; }

    public byte Estado { get; set; }

    // El endpoint de buscar/catalogo devuelve formato compacto (id/stock/precio/unidad/marca/categoria)
    // y el endpoint de detalle devuelve formato detallado (IdProducto/CantidadStock/...).
    public bool EsFormatoCompacto => IdProducto == 0 && Id > 0;
    public int IdResuelto => EsFormatoCompacto ? Id : IdProducto;
    public string UnidadResuelta => EsFormatoCompacto ? (Unidad ?? string.Empty) : UnidadMedida;
    public decimal PrecioResuelto => EsFormatoCompacto ? Precio : PrecioVenta;
    public int StockResuelto => EsFormatoCompacto ? Stock : CantidadStock;
    public string? MarcaResuelta => EsFormatoCompacto ? Marca : MarcaNombre;
    public string? CategoriaResuelta => EsFormatoCompacto ? Categoria : CategoriaNombre;
}
