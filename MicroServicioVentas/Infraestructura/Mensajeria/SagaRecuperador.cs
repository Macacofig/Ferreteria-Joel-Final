using MicroServicioVentas.Aplicacion.Modelos;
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
/// Recupera sagas que quedaron en estado <c>Pendiente</c> o <c>Compensando</c>
/// más tiempo del permitido. Reenvía el comando pendiente (descontar o restaurar
/// stock) para que el proceso continúe.
/// </summary>
public sealed class SagaRecuperador : BackgroundService
{
    private readonly IServiceProvider _proveedor;
    private readonly ILogger<SagaRecuperador> _logger;
    private readonly int _segundosAntesDeRecuperar;
    private readonly TimeSpan _intervalo;
    private readonly int _tamanoLote;

    public SagaRecuperador(
        IServiceProvider proveedor,
        IOptions<OpcionesSaga> opciones,
        ILogger<SagaRecuperador> logger)
    {
        _proveedor = proveedor;
        _logger = logger;
        _segundosAntesDeRecuperar = opciones.Value.SegundosAntesDeRecuperar;
        _intervalo = TimeSpan.FromSeconds(opciones.Value.IntervaloRecuperacionSegundos);
        _tamanoLote = opciones.Value.TamanoLote;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RecuperarAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el recuperador de sagas.");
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

    private async Task RecuperarAsync(CancellationToken ct)
    {
        await using AsyncServiceScope scope = _proveedor.CreateAsyncScope();

        IRepositorioSaga sagas = scope.ServiceProvider
            .GetRequiredService<CreadorRepositorio<IRepositorioSaga>>()
            .CrearRepositorio();

        ISagaOrquestador orquestador = scope.ServiceProvider
            .GetRequiredService<ISagaOrquestador>();

        DateTime limite = DateTime.Now.AddSeconds(-_segundosAntesDeRecuperar);

        IReadOnlyList<SagaState> pendientes =
            await sagas.ObtenerPendientesAsync(limite, ct);

        if (pendientes.Count == 0)
        {
            return;
        }

        _logger.LogInformation(
            "Recuperando {Cantidad} saga(s) pendientes.",
            pendientes.Count);

        foreach (SagaState saga in pendientes.Take(_tamanoLote))
        {
            try
            {
                if (saga.Tipo == TiposSaga.RegistroVenta)
                {
                    await orquestador.IniciarRegistroAsync(
                        new MensajeSagaVenta
                        {
                            CorrelationId = saga.CorrelationId,
                            IdVenta = saga.IdVenta,
                            Tipo = TiposSaga.RegistroVenta
                        }, ct);
                }
                else if (saga.Tipo == TiposSaga.AnulacionVenta)
                {
                    await orquestador.IniciarAnulacionAsync(
                        new MensajeSagaVenta
                        {
                            CorrelationId = saga.CorrelationId,
                            IdVenta = saga.IdVenta,
                            Tipo = TiposSaga.AnulacionVenta
                        }, ct);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "No se pudo recuperar la saga {CorrelationId} (tipo {Tipo}).",
                    saga.CorrelationId, saga.Tipo);
            }
        }
    }
}