using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Gateway del catálogo (MicroServicioProductos).</summary>
public interface IProductosConsulta
{
    Task<Result<IReadOnlyList<ProductoConsulta>>> BuscarAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductoConsulta>>> CatalogoAsync(
        bool soloActivos,
        string? token,
        CancellationToken ct = default);

    Task<Result<ProductoConsulta>> ObtenerAsync(
        int idProducto,
        string? token,
        CancellationToken ct = default);
}
