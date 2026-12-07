using MicroServicioReportes.Aplicacion.Modelos;

namespace MicroServicioReportes.Aplicacion.Puertos;

public interface IFuenteInventario
{
    Task<IReadOnlyList<ProductoInventario>> ObtenerAsync(string token, CancellationToken ct);
}

public interface IFuenteVentas
{
    Task<IReadOnlyList<VentaProducto>> ObtenerAsync(
        int cantidadMinima, string metodoPago, string token, CancellationToken ct);
}
