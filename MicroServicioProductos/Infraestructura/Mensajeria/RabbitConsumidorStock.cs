using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using MicroServicioProductos.Dominio.Puertos;
using MicroServicioProductos.Infraestructura.Conexion;
using MicroServicioProductos.Infraestructura.Factories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MicroServicioProductos.Infraestructura.Mensajeria;

/// <summary>
/// Consumidor de los comandos de stock de la saga de ventas. Aplica el
/// descuento o la restauración de todas las líneas en una sola transacción y
/// responde con <c>producto.actualizado</c> para que Ventas continúe la saga.
/// </summary>
public sealed class RabbitConsumidorStock : BackgroundService
{
    private const string EventoDescontar = "producto.descontar";
    private const string EventoRestaurar = "producto.restaurar";
    private const string OperacionDescontar = "descontar";
    private const string OperacionRestaurar = "restaurar";
    private const string RespuestaStock = "producto.actualizado";

    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web);

    private readonly ConexionRabbit _conexion;
    private readonly IServiceProvider _proveedor;
    private readonly ILogger<RabbitConsumidorStock> _logger;
    private readonly ConcurrentDictionary<string, DateTime> _procesados = new();

    private IChannel? _canal;

    public RabbitConsumidorStock(
        ConexionRabbit conexion,
        IServiceProvider proveedor,
        ILogger<RabbitConsumidorStock> logger)
    {
        _conexion = conexion;
        _proveedor = proveedor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _canal = await _conexion.CrearCanalConsumoAsync(stoppingToken);

                await _canal.BasicQosAsync(
                    prefetchSize: 0,
                    prefetchCount: 10,
                    global: false,
                    cancellationToken: stoppingToken);

                AsyncEventingBasicConsumer consumidor = new(_canal);
                consumidor.ReceivedAsync += ProcesarMensajeAsync;

                await _canal.BasicConsumeAsync(
                    queue: _conexion.Cola,
                    autoAck: false,
                    consumer: consumidor,
                    cancellationToken: stoppingToken);

                _logger.LogInformation(
                    "Consumidor de stock iniciado en la cola {Cola}.",
                    _conexion.Cola);

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error en el consumidor de stock; reintentando en 5s.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            finally
            {
                if (_canal is not null)
                {
                    try { await _canal.DisposeAsync(); } catch { }
                    _canal = null;
                }
            }
        }
    }

    private async Task ProcesarMensajeAsync(object sender, BasicDeliverEventArgs args)
    {
        string routingKey = args.RoutingKey;
        string contenido = Encoding.UTF8.GetString(args.Body.Span);

        bool ack = false;

        try
        {
            EventoStock? evento = JsonSerializer.Deserialize<EventoStock>(
                contenido, OpcionesJson);

            if (evento is null || evento.Lineas.Count == 0)
            {
                _logger.LogWarning(
                    "Comando de stock vacío o inválido ({RoutingKey}).",
                    routingKey);
                ack = true;
                return;
            }

            bool sumar = string.Equals(
                evento.Operacion,
                OperacionRestaurar,
                StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    routingKey,
                    EventoRestaurar,
                    StringComparison.OrdinalIgnoreCase);

            string clave = string.IsNullOrWhiteSpace(evento.Idempotencia)
                ? $"{evento.CorrelationId}:{evento.Operacion}"
                : evento.Idempotencia;

            EventoStockActualizado respuesta;

            if (_procesados.ContainsKey(clave))
            {
                _logger.LogInformation(
                    "Comando de stock {Clave} ya procesado; se reenvía la respuesta.",
                    clave);

                respuesta = RespuestaOk(evento);
            }
            else
            {
                respuesta = await AplicarStockAsync(evento, sumar);

                if (respuesta.Exito)
                {
                    _procesados[clave] = DateTime.UtcNow;
                    LimpiarProcesados();
                }
            }

            await _conexion.PublicarAsync(
                RespuestaStock,
                RespuestaStock,
                JsonSerializer.Serialize(respuesta, OpcionesJson),
                CancellationToken.None);

            ack = true;
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "No se pudo deserializar el comando de stock: {Contenido}",
                contenido);
            ack = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar {RoutingKey}; se reintentará.", routingKey);
        }

        try
        {
            if (_canal is not { IsOpen: true })
            {
                return;
            }

            if (ack)
            {
                await _canal.BasicAckAsync(
                    args.DeliveryTag, false, CancellationToken.None);
            }
            else
            {
                await _canal.BasicNackAsync(
                    args.DeliveryTag, false, true, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo confirmar/rechazar el mensaje de stock.");
        }
    }

    private async Task<EventoStockActualizado> AplicarStockAsync(
        EventoStock evento,
        bool sumar)
    {
        await using AsyncServiceScope scope = _proveedor.CreateAsyncScope();

        IMySqlUnitOfWork unidad =
            scope.ServiceProvider.GetRequiredService<IMySqlUnitOfWork>();
        IRepositoryProducto productos = scope.ServiceProvider
            .GetRequiredService<CreadorRepositorio<IRepositoryProducto>>()
            .CrearRepositorio();

        await unidad.IniciarAsync(CancellationToken.None);

        try
        {
            foreach (LineaStock linea in evento.Lineas)
            {
                bool aplicado = await productos.ActualizarStockAsync(
                    linea.IdProducto,
                    linea.Cantidad,
                    sumar,
                    CancellationToken.None);

                if (!aplicado)
                {
                    await unidad.RevertirAsync();

                    string accion = sumar ? "restaurar" : "descontar";
                    string mensaje = evento.Operacion == OperacionRestaurar
                        ? $"No se pudo restaurar el stock del producto {linea.IdProducto}."
                        : $"No se pudo {accion} el stock del producto {linea.IdProducto}: "
                          + "no existe, está inactivo o no hay stock suficiente.";

                    return RespuestaFallo(evento, mensaje);
                }
            }

            await unidad.ConfirmarAsync(CancellationToken.None);
            return RespuestaOk(evento);
        }
        catch
        {
            await unidad.RevertirAsync();
            throw;
        }
    }

    private static EventoStockActualizado RespuestaOk(EventoStock evento) => new()
    {
        CorrelationId = evento.CorrelationId,
        IdVenta = evento.IdVenta,
        Operacion = evento.Operacion,
        Exito = true,
        Mensaje = "Stock actualizado correctamente.",
        Idempotencia = evento.Idempotencia
    };

    private static EventoStockActualizado RespuestaFallo(
        EventoStock evento,
        string mensaje) => new()
    {
        CorrelationId = evento.CorrelationId,
        IdVenta = evento.IdVenta,
        Operacion = evento.Operacion,
        Exito = false,
        Mensaje = mensaje,
        Idempotencia = evento.Idempotencia
    };

    private void LimpiarProcesados()
    {
        if (_procesados.Count <= 500)
        {
            return;
        }

        DateTime limite = DateTime.UtcNow.AddHours(-6);

        foreach (KeyValuePair<string, DateTime> par in _procesados)
        {
            if (par.Value < limite)
            {
                _procesados.TryRemove(par.Key, out _);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_canal is not null)
        {
            try { await _canal.DisposeAsync(); } catch { }
        }

        await base.StopAsync(cancellationToken);
    }

    private sealed class EventoStock
    {
        public Guid IdEvento { get; set; }
        public string CorrelationId { get; set; } = string.Empty;
        public int IdVenta { get; set; }
        public string Operacion { get; set; } = string.Empty;
        public string Idempotencia { get; set; } = string.Empty;
        public List<LineaStock> Lineas { get; set; } = new();
    }

    private sealed class LineaStock
    {
        public int IdProducto { get; set; }
        public int Cantidad { get; set; }
    }

    private sealed class EventoStockActualizado
    {
        public Guid IdEvento { get; set; } = Guid.NewGuid();
        public string CorrelationId { get; set; } = string.Empty;
        public int IdVenta { get; set; }
        public string Operacion { get; set; } = string.Empty;
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string Idempotencia { get; set; } = string.Empty;
    }
}
