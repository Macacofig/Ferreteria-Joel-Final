using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Fachada de registro de venta (punto de entrada del proceso).</summary>
public interface IFachadaVenta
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
