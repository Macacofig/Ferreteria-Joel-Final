using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>
/// Caso de uso de registro de venta. La fachada de la interfaz vive en el
/// frontend; en el backend este contrato coordina la saga orquestada y la
/// persistencia local.
/// </summary>
public interface IProcesoRegistroVenta
{
    Task<CalculoVentaDto> CalcularAsync(
        SolicitudVenta solicitud,
        string? token,
        CancellationToken ct = default);

    Task<ResultadoVentaDto> RegistrarAsync(
        SolicitudVenta solicitud,
        int idEmpleado,
        string nombreEmpleado,
        string? token,
        CancellationToken ct = default);
}
