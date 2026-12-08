using MicroServicioVentas.Aplicacion.Utilidades;

namespace MicroServicioVentas.Dominio.Entidades;

/// <summary>
/// Línea de una venta. Además de la relación original (producto, cantidad,
/// precio y total) guarda una instantánea del nombre, código y unidad del
/// producto para que el historial, el detalle y el comprobante no necesiten
/// consultar la base de datos del microservicio de productos.
/// </summary>
public sealed class DetalleVenta
{
    public int IdDetalleVenta { get; set; }

    public int IdVenta { get; set; }

    public int IdProducto { get; set; }

    public string NombreProducto { get; set; } = string.Empty;

    public string CodigoProducto { get; set; } = string.Empty;

    public string UnidadMedida { get; set; } = string.Empty;

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal TotalProducto { get; set; }

    public DateTime FechaRegistro { get; set; } = FechaBolivia.Ahora();

    public int IdEmpleadoResponsable { get; set; }
}
