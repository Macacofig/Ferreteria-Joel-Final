using MicroServicioVentas.Dominio.Entidades;

namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>Puerto de salida para la tabla de negocio venta.</summary>
public interface IRepositorioVenta
{
    Task<IReadOnlyList<VentaProductoResumen>> ResumirPorProductoAsync(
        int cantidadMinima, string metodoPago, CancellationToken ct = default);

    Task<int> InsertarAsync(
        Venta venta,
        IReadOnlyList<DetalleVenta> detalles,
        CancellationToken ct = default);

    Task AsignarCodigoAsync(int idVenta, string codigo, CancellationToken ct = default);

    Task<Venta?> ObtenerPorIdAsync(int idVenta, CancellationToken ct = default);

    Task<IReadOnlyList<Venta>> ListarAsync(CancellationToken ct = default);

    Task<IReadOnlyList<DetalleVenta>> ObtenerDetallesAsync(
        int idVenta,
        CancellationToken ct = default);

    Task<bool> MarcarCompletadaAsync(
        int idVenta,
        DateTime fecha,
        CancellationToken ct = default);

    Task<bool> MarcarAnuladaAsync(
        int idVenta,
        string motivo,
        int? idEmpleadoAnulacion,
        string? nombreEmpleadoAnulacion,
        DateTime fecha,
        CancellationToken ct = default);

    Task<bool> OutboxEstadoAsync(
        int idVenta,
        string estado,
        CancellationToken ct = default);
}
