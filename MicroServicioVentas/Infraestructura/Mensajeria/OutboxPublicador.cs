using System.Text.Json;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Fabricas;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
namespace MicroServicioVentas.Infraestructura.Mensajeria;

/// <summary>
/// Proceso en segundo plano que lee eventos pendientes de la tabla Outbox y los
/// publica en RabbitMQ. Marca como <c>Publicado</c> los que se confirman e
/// incrementa el contador de los que fallan; al superar el máximo quedan en
/// <c>Error</c> para inspección manual.
/// </summary>
public sealed class OutboxPublicador : BackgroundService
{
    private readonly IServiceProvider _proveedor;
    private readonly ConexionRabbit _conexion;
    private readonly ILogger<OutboxPublicador> _logger;
    private readonly int _maximoIntentos;
    private readonly int _tamanoLote;
    private readonly TimeSpan _intervalo;

    public OutboxPublicador(
        IServiceProvider proveedor,
        ConexionRabbit conexion,
        IOptions<OpcionesRabbitMq> opciones,
        IOptions<OpcionesSaga> opcionesSaga,
        ILogger<OutboxPublicador> logger)
    {
        _proveedor = proveedor;
        _conexion = conexion;
        _logger = logger;
        _maximoIntentos = opcionesSaga.Value.MaximoIntentos;
        _tamanoLote = opcionesSaga.Value.TamanoLote;
        _intervalo = TimeSpan.FromSeconds(opcionesSaga.Value.IntervaloPublicacionSegundos);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublicarLoteAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el publicador de Outbox.");
            }

            try
            {
                await Task.Delay(_intervalo, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task PublicarLoteAsync(CancellationToken ct)
    {
        await using AsyncServiceScope scope = _proveedor.CreateAsyncScope();

        IRepositorioOutbox outbox = scope.ServiceProvider
            .GetRequiredService<CreadorRepositorio<IRepositorioOutbox>>()
            .CrearRepositorio();

        IUnidadDeTrabajo unidad = scope.ServiceProvider
            .GetRequiredService<IUnidadDeTrabajo>();

        await unidad.IniciarAsync(ct);

        try
        {
            IReadOnlyList<EventoOutbox> pendientes =
                await outbox.ObtenerPendientesAsync(_tamanoLote, ct);

            if (pendientes.Count == 0)
            {
                await unidad.RevertirAsync();
                return;
            }

            foreach (EventoOutbox evento in pendientes)
            {
                try
                {
                    await _conexion.PublicarAsync(
                        evento.RoutingKey,
                        evento.TipoEvento,
                        evento.ContenidoEvento,
                        ct);

                    await outbox.MarcarPublicadoAsync(evento.Id, ct);
                    _logger.LogDebug(
                        "Evento Outbox {Id} publicado (routing: {RoutingKey}).",
                        evento.Id, evento.RoutingKey);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Fallo al publicar evento Outbox {Id}; intento {Intentos}/{Maximo}.",
                        evento.Id, evento.NumeroIntentos + 1, _maximoIntentos);

                    await outbox.RegistrarIntentoFallidoAsync(
                        evento.Id,
                        ex.Message,
                        _maximoIntentos,
                        ct);
                }
            }

            await unidad.ConfirmarAsync(ct);
        }
        catch (Exception)
        {
            await unidad.RevertirAsync();
            throw;
        }
    }
}