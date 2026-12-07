namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Producto resuelto desde MicroServicioProductos.</summary>
public sealed class ProductoConsulta
{
    public int IdProducto { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? Marca { get; set; }

    public string? Categoria { get; set; }

    public string UnidadMedida { get; set; } = string.Empty;

    public decimal PrecioVenta { get; set; }

    public int CantidadStock { get; set; }

    public byte Estado { get; set; } = 1;
}
