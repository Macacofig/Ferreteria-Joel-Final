using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Dominio.Resultados;
using MicroServicioVentas.Infraestructura.Fabricas;
using MicroServicioVentas.Aplicacion.Utilidades;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Caso de uso de actualización de stock. No accede a la base de datos de
/// Productos: prepara el comando y lo deja en la tabla Outbox dentro de la
/// misma transacción local que la venta. El publicador lo envía a RabbitMQ y
/// Productos aplica el cambio de forma idempotente.
/// </summary>
public sealed class GestorActualizacionStock : IGestorActualizacionStock
{
    private readonly IRepositorioOutbox _outbox;

    public GestorActualizacionStock(
        CreadorRepositorio<IRepositorioOutbox> creadorOutbox)
    {
        _outbox = creadorOutbox.CrearRepositorio();
    }

    public Task<Result> SolicitarDescuentoAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        CancellationToken ct = default) =>
        EncolarAsync(
            idVenta,
            lineas,
            correlationId,
            OperacionesStock.Descontar,
            EventosSaga.ProductoDescontar,
            ct);

    public Task<Result> SolicitarRestauracionAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        CancellationToken ct = default) =>
        EncolarAsync(
            idVenta,
            lineas,
            correlationId,
            OperacionesStock.Restaurar,
            EventosSaga.ProductoRestaurar,
            ct);

    private async Task<Result> EncolarAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        string operacion,
        string routingKey,
        CancellationToken ct)
    {
        if (idVenta <= 0)
        {
            return Result.Fallo("La venta no es válida.", TipoError.Validacion);
        }

        if (correlationId.Length == 0)
        {
            return Result.Fallo(
                "La correlación de la saga es obligatoria.",
                TipoError.Saga);
        }

        if (lineas.Count == 0)
        {
            return Result.Fallo(
                "No hay líneas de producto para actualizar el stock.",
                TipoError.Validacion);
        }

        EventoStock evento = new()
        {
            CorrelationId = correlationId,
            IdVenta = idVenta,
            Operacion = operacion,
            Idempotencia = $"venta:{idVenta}:{operacion}",
            Lineas = lineas.Select(l => new LineaStock
            {
                IdProducto = l.IdProducto,
                Cantidad = l.Cantidad
            }).ToList()
        };

        await _outbox.InsertarAsync(new EventoOutbox
        {
            TipoEvento = routingKey,
            RoutingKey = routingKey,
            ContenidoEvento = JsonSerializer.Serialize(evento),
            Estado = EstadosOutbox.Pendiente,
            FechaCreacion = FechaBolivia.Ahora(),
            CorrelationId = correlationId
        }, ct);

        return Result.OkConMensaje(
            $"Comando {routingKey} registrado en Outbox.");
    }
}
