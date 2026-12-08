using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>
/// Caso de uso de anulación de venta. La fachada de la interfaz vive en el
/// frontend; en el backend este contrato ejecuta la saga independiente de
/// restauración de stock.
/// </summary>
public interface IProcesoAnulacionVenta
{
    Task<ResultadoVentaDto> AnularAsync(
        int idVenta,
        string motivo,
        int idEmpleado,
        string nombreEmpleado,
        string? claveIdempotencia,
        string? token,
        CancellationToken ct = default);
}
