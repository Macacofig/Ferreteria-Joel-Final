using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Fachada de actualización de stock: habla con Productos por mensajes.</summary>
public interface IFachadaActualizacion
{
    Task<Result> SolicitarDescuentoAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        CancellationToken ct = default);

    Task<Result> SolicitarRestauracionAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        CancellationToken ct = default);
}
