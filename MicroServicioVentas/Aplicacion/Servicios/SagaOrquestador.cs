using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Fabricas;
using Microsoft.Extensions.Logging;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Orquestador persistente de las sagas. Cada transición se guarda en
/// <c>saga_state</c> junto con el cambio de la venta y el evento de Outbox; si
/// el proceso se interrumpe, el recuperador reenvía el paso pendiente.
/// </summary>
public sealed class SagaOrquestador : ISagaOrquestador
{
    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web);

    private readonly CreadorRepositorio<IRepositorioVenta> _creadorVentas;
    private readonly CreadorRepositorio<IRepositorioSaga> _creadorSagas;
    private readonly CreadorRepositorio<IRepositorioOutbox> _creadorOutbox;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IEsperaSagas _esperas;
    private readonly ILogger<SagaOrquestador> _logger;

    public SagaOrquestador(
        CreadorRepositorio<IRepositorioVenta> creadorVentas,
        CreadorRepositorio<IRepositorioSaga> creadorSagas,
        CreadorRepositorio<IRepositorioOutbox> creadorOutbox,
        IUnidadDeTrabajo unidad,
        IEsperaSagas esperas,
        ILogger<SagaOrquestador> logger)
    {
        _creadorVentas = creadorVentas;
        _creadorSagas = creadorSagas;
        _creadorOutbox = creadorOutbox;
        _unidad = unidad;
        _esperas = esperas;
        _logger = logger;
    }

    public Task IniciarRegistroAsync(
        MensajeSagaVenta mensaje,
        CancellationToken ct = default) =>
        ReenviarComandoAsync(
            mensaje.CorrelationId,
            TiposSaga.RegistroVenta,
            EventosSaga.ProductoDescontar,
            OperacionesStock.Descontar,
            ct);

    public Task IniciarAnulacionAsync(
        MensajeSagaVenta mensaje,
        CancellationToken ct = default) =>
        ReenviarComandoAsync(
            mensaje.CorrelationId,
            TiposSaga.AnulacionVenta,
            EventosSaga.ProductoRestaurar,
            OperacionesStock.Restaurar,
            ct);

    /// <summary>
    /// Reenvía el comando de stock de una saga que quedó pendiente (por ejemplo,
    /// si el proceso se cayó antes de que el Outbox se publicara). El mensaje
    /// conserva la clave de idempotencia, así que Productos no aplica dos veces
    /// el mismo cambio.
    /// </summary>
    private async Task ReenviarComandoAsync(
        string correlationId,
        string tipoSaga,
        string routingKey,
        string operacion,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return;
        }

        await _unidad.IniciarAsync(ct);

        try
        {
            IRepositorioSaga sagas = _creadorSagas.CrearRepositorio();
            SagaState? saga = await sagas.ObtenerPorCorrelationAsync(correlationId, ct);

            if (saga is null
                || saga.Tipo != tipoSaga
                || saga.Estado is EstadosSaga.Completado
                    or EstadosSaga.Cancelado
                    or EstadosSaga.Error)
            {
                await _unidad.RevertirAsync();
                return;
            }

            IReadOnlyList<LineaStock> lineas =
                await ObtenerLineasAsync(saga, ct);

            if (lineas.Count == 0)
            {
                await _unidad.RevertirAsync();
                _logger.LogWarning(
                    "La saga {CorrelationId} no tiene líneas para reenviar.",
                    correlationId);
                return;
            }

            IRepositorioOutbox outbox = _creadorOutbox.CrearRepositorio();
            DateTime ahora = DateTime.Now;

            EventoStock evento = new()
            {
                CorrelationId = saga.CorrelationId,
                IdVenta = saga.IdVenta,
                Operacion = operacion,
                Idempotencia = $"venta:{saga.IdVenta}:{operacion}",
                Lineas = lineas.ToList()
            };

            await outbox.InsertarAsync(new EventoOutbox
            {
                TipoEvento = routingKey,
                RoutingKey = routingKey,
                ContenidoEvento = JsonSerializer.Serialize(evento, OpcionesJson),
                Estado = EstadosOutbox.Pendiente,
                FechaCreacion = ahora,
                CorrelationId = saga.CorrelationId
            }, ct);

            saga.Intentos++;
            saga.FechaActualizacion = ahora;
            await sagas.ActualizarAsync(saga, ct);

            await _unidad.ConfirmarAsync(ct);

            _logger.LogInformation(
                "Se reenvió el comando {RoutingKey} de la saga {CorrelationId}.",
                routingKey,
                correlationId);
        }
        catch (Exception ex)
        {
            await _unidad.RevertirAsync();
            _logger.LogError(
                ex,
                "No se pudo reenviar el comando de la saga {CorrelationId}",
                correlationId);
            throw;
        }
    }

    private async Task<IReadOnlyList<LineaStock>> ObtenerLineasAsync(
        SagaState saga,
        CancellationToken ct)
    {
        if (saga.Tipo == TiposSaga.RegistroVenta)
        {
            return string.IsNullOrWhiteSpace(saga.Payload)
                ? Array.Empty<LineaStock>()
                : JsonSerializer.Deserialize<List<LineaStock>>(
                    saga.Payload, OpcionesJson) ?? new List<LineaStock>();
        }

        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        IReadOnlyList<DetalleVenta> detalles =
            await ventas.ObtenerDetallesAsync(saga.IdVenta, ct);

        return detalles
            .Select(d => new LineaStock
            {
                IdProducto = d.IdProducto,
                Cantidad = d.Cantidad
            })
            .ToList();
    }

    public async Task ProcesarStockAsync(
        EventoStockActualizado mensaje,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(mensaje.CorrelationId))
        {
            _logger.LogWarning("Evento de stock sin correlación; se ignora.");
            return;
        }

        if (mensaje.Idempotencia.Length > 0)
        {
            // El consumidor de Ventas también es idempotente: si RabbitMQ
            // reentrega la misma respuesta, el estado de la saga ya está
            // cerrado y no se vuelve a aplicar.
        }

        await _unidad.IniciarAsync(ct);

        try
        {
            IRepositorioSaga sagas = _creadorSagas.CrearRepositorio();
            SagaState? saga =
                await sagas.ObtenerPorCorrelationAsync(mensaje.CorrelationId, ct);

            if (saga is null)
            {
                await _unidad.RevertirAsync();
                _logger.LogWarning(
                    "No existe la saga {CorrelationId}.",
                    mensaje.CorrelationId);
                return;
            }

            if (saga.Estado is EstadosSaga.Completado or EstadosSaga.Cancelado)
            {
                await _unidad.RevertirAsync();
                return;
            }

            if (mensaje.IdVenta > 0 && mensaje.IdVenta != saga.IdVenta)
            {
                saga.IdVenta = mensaje.IdVenta;
            }

            bool esRegistro = saga.Tipo == TiposSaga.RegistroVenta;

            if (esRegistro)
            {
                await ProcesarRegistroAsync(saga, mensaje, ct);
            }
            else
            {
                await ProcesarAnulacionAsync(saga, mensaje, ct);
            }
        }
        catch (Exception ex)
        {
            await _unidad.RevertirAsync();
            _logger.LogError(
                ex,
                "Error al procesar la respuesta de stock de la saga {CorrelationId}",
                mensaje.CorrelationId);
            throw;
        }
    }

    private async Task ProcesarRegistroAsync(
        SagaState saga,
        EventoStockActualizado mensaje,
        CancellationToken ct)
    {
        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        IRepositorioSaga sagas = _creadorSagas.CrearRepositorio();
        IRepositorioOutbox outbox = _creadorOutbox.CrearRepositorio();
        DateTime ahora = DateTime.Now;

        if (!mensaje.Exito)
        {
            // Compensación: la venta no se concreta; queda el historial con
            // outbox_estado Cancelado y la saga cerrada como cancelada.
            await ventas.OutboxEstadoAsync(
                saga.IdVenta, EstadosOutboxVenta.Cancelado, ct);

            saga.Estado = EstadosSaga.Cancelado;
            saga.PasoActual = PasosSaga.Compensar;
            saga.UltimoError = mensaje.Mensaje;
            saga.FechaActualizacion = ahora;
            await sagas.ActualizarAsync(saga, ct);

            await _unidad.ConfirmarAsync(ct);

            _esperas.Completar(
                saga.CorrelationId,
                ResultadoVentaDto.Fallo(
                    string.IsNullOrWhiteSpace(mensaje.Mensaje)
                        ? "No se pudo descontar el stock. La venta fue cancelada."
                        : mensaje.Mensaje));

            return;
        }

        await ventas.MarcarCompletadaAsync(saga.IdVenta, ahora, ct);

        saga.Estado = EstadosSaga.Completado;
        saga.PasoActual = PasosSaga.Finalizado;
        saga.FechaActualizacion = ahora;
        await sagas.ActualizarAsync(saga, ct);

        Venta? venta = await ventas.ObtenerPorIdAsync(saga.IdVenta, ct);

        if (venta is null)
        {
            await _unidad.RevertirAsync();
            _esperas.Completar(
                saga.CorrelationId,
                ResultadoVentaDto.Fallo("La venta ya no existe."));
            return;
        }

        IReadOnlyList<DetalleVenta> detalles =
            await ventas.ObtenerDetallesAsync(saga.IdVenta, ct);

        ComprobanteVentaDto comprobante =
            ServicioVentas.ConstruirComprobante(venta, detalles);

        EventoVentaFinalizada evento = new()
        {
            CorrelationId = saga.CorrelationId,
            IdVenta = saga.IdVenta,
            TipoEvento = EventosSaga.VentaCompletada,
            ComprobanteJson = JsonSerializer.Serialize(comprobante, OpcionesJson)
        };

        await outbox.InsertarAsync(new EventoOutbox
        {
            TipoEvento = EventosSaga.VentaCompletada,
            RoutingKey = EventosSaga.VentaCompletada,
            ContenidoEvento = JsonSerializer.Serialize(evento, OpcionesJson),
            Estado = EstadosOutbox.Pendiente,
            FechaCreacion = ahora,
            CorrelationId = saga.CorrelationId
        }, ct);

        await _unidad.ConfirmarAsync(ct);

        ResultadoVentaDto resultado = new()
        {
            Exito = true,
            Mensaje = "Venta registrada correctamente.",
            Id = venta.IdCliente,
            Ci = venta.CiCliente,
            Nombre = venta.NombreCliente,
            IdVenta = venta.IdVenta,
            CodigoVenta = venta.CodigoVenta,
            MontoSubtotal = venta.MontoSubtotal,
            MontoDescuento = venta.MontoDescuento,
            DescuentoDetalle = venta.DescuentoDetalle,
            MontoTotal = venta.MontoTotal,
            Detalles = detalles.Select(MapeoVentas.ALineaDto).ToList()
        };

        _esperas.Completar(saga.CorrelationId, resultado);
    }

    private async Task ProcesarAnulacionAsync(
        SagaState saga,
        EventoStockActualizado mensaje,
        CancellationToken ct)
    {
        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        IRepositorioSaga sagas = _creadorSagas.CrearRepositorio();
        IRepositorioOutbox outbox = _creadorOutbox.CrearRepositorio();
        DateTime ahora = DateTime.Now;

        DatosAnulacion? datos = string.IsNullOrWhiteSpace(saga.Payload)
            ? null
            : JsonSerializer.Deserialize<DatosAnulacion>(saga.Payload, OpcionesJson);

        if (!mensaje.Exito)
        {
            // La venta sigue vigente: se restaura su outbox_estado y la saga
            // queda con error para que el usuario pueda reintentar.
            await ventas.OutboxEstadoAsync(
                saga.IdVenta, EstadosOutboxVenta.Completado, ct);

            saga.Estado = EstadosSaga.Error;
            saga.PasoActual = PasosSaga.RestaurarStock;
            saga.UltimoError = mensaje.Mensaje;
            saga.FechaActualizacion = ahora;
            await sagas.ActualizarAsync(saga, ct);

            await _unidad.ConfirmarAsync(ct);

            _esperas.Completar(
                saga.CorrelationId,
                ResultadoVentaDto.Fallo(
                    string.IsNullOrWhiteSpace(mensaje.Mensaje)
                        ? "No se pudo restaurar el stock. La venta continúa vigente."
                        : mensaje.Mensaje));

            return;
        }

        bool anulada = await ventas.MarcarAnuladaAsync(
            saga.IdVenta,
            datos?.Motivo ?? "Anulación solicitada.",
            datos?.IdEmpleado,
            datos?.NombreEmpleado,
            ahora,
            ct);

        if (!anulada)
        {
            // Idempotencia/race: si ya estaba anulada, confirmar saga sin duplicar efectos.
            Venta? actual = await ventas.ObtenerPorIdAsync(saga.IdVenta, ct);
            if (actual is not null && string.Equals(actual.EstadoVenta, EstadosVenta.Anulada, StringComparison.OrdinalIgnoreCase))
            {
                saga.Estado = EstadosSaga.Completado;
                saga.PasoActual = PasosSaga.Finalizado;
                saga.FechaActualizacion = ahora;
                await sagas.ActualizarAsync(saga, ct);
                await _unidad.ConfirmarAsync(ct);
                _esperas.Completar(saga.CorrelationId, new ResultadoVentaDto
                {
                    Exito = true,
                    Mensaje = "La venta ya se encontraba anulada.",
                    IdVenta = saga.IdVenta
                });
                return;
            }

            await _unidad.RevertirAsync();
            _esperas.Completar(saga.CorrelationId, ResultadoVentaDto.Fallo(
                "No se pudo confirmar la anulación de la venta. Intente nuevamente."));
            return;
        }

        saga.Estado = EstadosSaga.Completado;
        saga.PasoActual = PasosSaga.Finalizado;
        saga.FechaActualizacion = ahora;
        await sagas.ActualizarAsync(saga, ct);

        EventoVentaFinalizada evento = new()
        {
            CorrelationId = saga.CorrelationId,
            IdVenta = saga.IdVenta,
            TipoEvento = EventosSaga.VentaCancelada
        };

        await outbox.InsertarAsync(new EventoOutbox
        {
            TipoEvento = EventosSaga.VentaCancelada,
            RoutingKey = EventosSaga.VentaCancelada,
            ContenidoEvento = JsonSerializer.Serialize(evento, OpcionesJson),
            Estado = EstadosOutbox.Pendiente,
            FechaCreacion = ahora,
            CorrelationId = saga.CorrelationId
        }, ct);

        await _unidad.ConfirmarAsync(ct);

        _esperas.Completar(
            saga.CorrelationId,
            new ResultadoVentaDto
            {
                Exito = true,
                Mensaje = "Venta anulada correctamente. El stock fue restaurado.",
                IdVenta = saga.IdVenta
            });
    }
}
