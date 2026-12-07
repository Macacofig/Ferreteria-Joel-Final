using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Consultas de ventas, detalle y comprobante.</summary>
public interface IServicioVentas
{
    Task<Result<IReadOnlyList<VentaListadoDto>>> ListarAsync(
        CancellationToken ct = default);

    Task<Result<DetalleVentaDto>> ObtenerDetalleAsync(
        int idVenta,
        CancellationToken ct = default);

    Task<Result<ComprobanteVentaDto>> ObtenerComprobanteAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);

    Task<Result<byte[]>> ObtenerComprobantePdfAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);
}
