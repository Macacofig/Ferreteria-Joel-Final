using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Gateway del microservicio de reportes para el comprobante.</summary>
public interface IReportesConsulta
{
    Task<ComprobanteVentaDto?> ObtenerComprobanteAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);

    Task<byte[]?> ObtenerComprobantePdfAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);

    /// <summary>
    /// Asegura que Reportes tenga el comprobante antes de responder a la UI.
    /// La generación automática también llega por el evento venta.completada;
    /// esta llamada evita la carrera entre el evento y la petición del PDF.
    /// </summary>
    Task<bool> GuardarComprobanteAsync(
        ComprobanteVentaDto comprobante,
        string? token,
        CancellationToken ct = default);
}
