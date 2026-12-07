using MicroServicioProductos.Aplicacion.Modelos;
using MicroServicioProductos.Dominio.Entidades;
using MicroServicioProductos.Dominio.Resultados;

namespace MicroServicioProductos.Aplicacion.Puertos;

/// <summary>
/// Casos de uso exclusivos del catálogo de productos. Las categorías, marcas
/// e histórico tienen sus propios puertos; aquí solo queda lo que ocurre sobre
/// la tabla producto.
/// </summary>
public interface IServicioProductos
{
    Task<Result<IReadOnlyList<Producto>>> ListarAsync(
        string? ordenarPor,
        string? direccion,
        bool incluirInactivos,
        CancellationToken ct = default);

    Task<Result<Producto>> ObtenerPorIdAsync(
        int idProducto,
        CancellationToken ct = default);

    Task<Result<string>> ObtenerSiguienteCodigoAsync(
        CancellationToken ct = default);

    Task<Result<int>> CrearAsync(
        CrearProductoRequest solicitud,
        CancellationToken ct = default);

    Task<Result> ActualizarAsync(
        int idProducto,
        ActualizarProductoRequest solicitud,
        CancellationToken ct = default);

    Task<Result> DarDeBajaAsync(
        int idProducto,
        CancellationToken ct = default);

    Task<Result> ReactivarAsync(
        int idProducto,
        CancellationToken ct = default);

    /// <summary>
    /// Suma o resta el stock de un producto (usado por la saga de ventas).
    /// Devuelve 409 si el producto no existe/no está activo, o si al
    /// descontar el stock quedaría negativo.
    /// </summary>
    Task<Result> ActualizarStockAsync(
        int idProducto,
        int cantidad,
        bool sumar,
        CancellationToken ct = default);
}
