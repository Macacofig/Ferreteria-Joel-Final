using System.Text;
using System.Text.Json;
using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MicroServicioReportes.Infraestructura.Mensajeria;

/// <summary>
/// Consumidor de la cola de reportes. Escucha <c>venta.completada</c> y genera
/// automaticamente el comprobante de la venta.
/// </summary>
public sealed class RabbitConsumidor : BackgroundService
{
    private const string EventoVentaCompletada = "venta.completada";

    private readonly ConexionRabbit _conexion;
    private readonly IServiceProvider _proveedor;
    private readonly ILogger<RabbitConsumidor> _logger;

    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web);

    public RabbitConsumidor(
        ConexionRabbit conexion,
        IServiceProvider proveedor,
        ILogger<RabbitConsumidor> logger)
    {
        _conexion = conexion;
        _proveedor = proveedor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Reportes: iniciando consumidor de RabbitMQ...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using IChannel canal =
                    await _conexion.CrearCanalConsumoAsync(stoppingToken);

                AsyncEventingBasicConsumer consumidor = new(canal);
                consumidor.ReceivedAsync += async (_, ea) =>
                {
                    string mensaje = Encoding.UTF8.GetString(ea.Body.ToArray());

                    try
                    {
                        EventoVentaFinalizada? evento =
                            JsonSerializer.Deserialize<EventoVentaFinalizada>(
                                mensaje, OpcionesJson);

                        if (evento is null || evento.TipoEvento != EventoVentaCompletada)
                        {
                            await canal.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                            return;
                        }

                        ComprobanteVentaData? comprobante =
                            JsonSerializer.Deserialize<ComprobanteVentaData>(
                                evento.ComprobanteJson, OpcionesJson);

                        if (comprobante is null)
                        {
                            _logger.LogWarning(
                                "Reportes: venta {IdVenta} sin comprobante valido.", evento.IdVenta);
                            await canal.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                            return;
                        }

                        await using AsyncServiceScope scope = _proveedor.CreateAsyncScope();
                        IFacturaService servicio =
                            scope.ServiceProvider.GetRequiredService<IFacturaService>();

                        string usuario = string.IsNullOrWhiteSpace(comprobante.NombreEmpleadoResponsable)
                            ? "Sistema de ventas"
                            : comprobante.NombreEmpleadoResponsable;

                        var resultado = await servicio.ProcesarVentaCompletadaAsync(
                            comprobante, usuario, stoppingToken);

                        if (resultado.EsFallo)
                        {
                            _logger.LogError(
                                "Error generando factura {IdVenta}: {Error}",
                                evento.IdVenta,
                                resultado.Error);

                            await canal.BasicNackAsync(
                                ea.DeliveryTag,
                                false,
                                true,
                                stoppingToken);

                            return;
                        }

                        _logger.LogInformation(
                            "Factura generada para venta {IdVenta}.",
                            evento.IdVenta);

                        await canal.BasicAckAsync(
                            ea.DeliveryTag,
                            false,
                            stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Reportes: error procesando mensaje RabbitMQ.");
                        try
                        {
                            await canal.BasicNackAsync(ea.DeliveryTag, false, true, stoppingToken);
                        }
                        catch (Exception nackEx)
                        {
                            _logger.LogError(nackEx, "Reportes: no se pudo hacer NACK del mensaje.");
                        }
                    }
                };

                await canal.BasicConsumeAsync(
                    queue: _conexion.Cola,
                    autoAck: false,
                    consumer: consumidor,
                    cancellationToken: stoppingToken);

                _logger.LogInformation("Reportes: consumidor escuchando cola {Cola}.", _conexion.Cola);

                // Mantener el canal vivo hasta cancelacion o cierre inesperado.
                var cierreCanal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                canal.ChannelShutdownAsync += (_, _) => { cierreCanal.TrySetResult(); return Task.CompletedTask; };
                using CancellationTokenRegistration reg = stoppingToken.Register(() => cierreCanal.TrySetCanceled(stoppingToken));
                await cierreCanal.Task;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reportes: error en consumidor RabbitMQ; reintentando en 5s.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private sealed class EventoVentaFinalizada
    {
        public Guid IdEvento { get; set; }
        public string CorrelationId { get; set; } = string.Empty;
        public int IdVenta { get; set; }
        public string TipoEvento { get; set; } = string.Empty;
        public string ComprobanteJson { get; set; } = string.Empty;
    }
}
