using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Fachada de anulación de venta (saga independiente).</summary>
public interface IFachadaAnulacion
{
    Task<ResultadoVentaDto> AnularAsync(
        int idVenta,
        string motivo,
        int idEmpleado,
        string nombreEmpleado,
        string? token,
        CancellationToken ct = default);
}
