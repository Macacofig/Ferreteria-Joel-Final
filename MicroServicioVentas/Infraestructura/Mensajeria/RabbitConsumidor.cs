using System.Text;
using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Aplicacion.Servicios;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Fabricas;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.Extensions.DependencyInjection;
namespace MicroServicioVentas.Infraestructura.Mensajeria;

/// <summary>
/// Consumidor de la cola <c>ventaCola</c>. Procesa las respuestas de Productos
/// (<c>producto.actualizado</c>) y los eventos de cancelación desde otros
/// orígenes (<c>venta.cancelada</c>) y delega en el orquestador.
/// </summary>
public sealed class RabbitConsumidor : BackgroundService
{
    private readonly ConexionRabbit _conexion;
    private readonly IServiceProvider _proveedor;
    private readonly ILogger<RabbitConsumidor> _logger;
    private readonly int _maximoIntentos;
    private IChannel? _canal;

    public RabbitConsumidor(
        ConexionRabbit conexion,
        IServiceProvider proveedor,
        IOptions<OpcionesSaga> opcionesSaga,
        ILogger<RabbitConsumidor> logger)
    {
        _conexion = conexion;
        _proveedor = proveedor;
        _logger = logger;
        _maximoIntentos = opcionesSaga.Value.MaximoIntentos;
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
                    "Consumidor de {Cola} iniciado.", _conexion.Cola);

                // Mantenemos el canal vivo hasta que se cancele o falle.
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el consumidor de RabbitMQ; reintentando en 5s.");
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

    private async Task ProcesarMensajeAsync(
        object sender,
        BasicDeliverEventArgs args)
    {
        string routingKey = args.RoutingKey;
        string contenido = Encoding.UTF8.GetString(args.Body.Span);

        _logger.LogDebug(
            "Mensaje recibido: {RoutingKey} ({Longitud} bytes)",
            routingKey, contenido.Length);

        bool ack = false;

        try
        {
            await using AsyncServiceScope scope = _proveedor.CreateAsyncScope();

            ISagaOrquestador orquestador =
                scope.ServiceProvider.GetRequiredService<ISagaOrquestador>();

            switch (routingKey)
            {
                case EventosSaga.ProductoActualizado:
                    EventoStockActualizado? eventoStock =
                        JsonSerializer.Deserialize<EventoStockActualizado>(
                            contenido, OpcionesJson);
                    if (eventoStock is not null)
                    {
                        await orquestador.ProcesarStockAsync(eventoStock);
                    }
                    break;

                case EventosSaga.VentaCancelada:
                    EventoVentaFinalizada? eventoCancelada =
                        JsonSerializer.Deserialize<EventoVentaFinalizada>(
                            contenido, OpcionesJson);
                    if (eventoCancelada is not null)
                    {
                        // Este evento puede venir de otra instancia o del propio
                        // orquestador; no requiere acción adicional en Ventas.
                        _logger.LogInformation(
                            "Evento de venta cancelada recibido: {IdVenta}",
                            eventoCancelada.IdVenta);
                    }
                    break;

                default:
                    _logger.LogWarning(
                        "Routing key no reconocida: {RoutingKey}", routingKey);
                    break;
            }

            ack = true;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "No se pudo deserializar el mensaje: {Contenido}", contenido);
            // Mensaje mal formado: no se reintenta.
            ack = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar {RoutingKey}", routingKey);
            // El mensaje se rechaza para reintento (requeue=true) hasta el máximo.
        }

        try
        {
            if (_canal is not null && _canal.IsOpen)
            {
                if (ack)
                {
                    await _canal.BasicAckAsync(
                        deliveryTag: args.DeliveryTag,
                        multiple: false,
                        cancellationToken: CancellationToken.None);
                }
                else
                {
                    await _canal.BasicNackAsync(
                        deliveryTag: args.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: CancellationToken.None);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo confirmar/rechazar el mensaje.");
        }
    }

    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web);

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_canal is not null)
        {
            try { await _canal.DisposeAsync(); } catch { }
        }
        await base.StopAsync(cancellationToken);
    }
}