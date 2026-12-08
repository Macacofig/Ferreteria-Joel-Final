using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>
/// Caso de uso de actualización de stock: prepara el comando y lo deja en el
/// Outbox. La comunicación con Productos sigue siendo por RabbitMQ.
/// </summary>
public interface IGestorActualizacionStock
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
