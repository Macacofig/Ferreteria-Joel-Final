namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Línea de un comando de stock.</summary>
public sealed class LineaStock
{
    public int IdProducto { get; set; }

    public int Cantidad { get; set; }
}
