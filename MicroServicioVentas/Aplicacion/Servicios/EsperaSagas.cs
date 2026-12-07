using System.Collections.Concurrent;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Registro en memoria que permite a la petición HTTP esperar el desenlace de
/// la saga orquestada. La correlación se crea antes de publicar el primer
/// comando y el consumidor de RabbitMQ la completa cuando la saga termina.
/// </summary>
public sealed class EsperaSagas : IEsperaSagas
{
    private readonly ConcurrentDictionary<
        string,
        TaskCompletionSource<ResultadoVentaDto>> _esperas = new();

    public void Registrar(string correlationId)
    {
        _esperas.TryAdd(
            correlationId,
            new TaskCompletionSource<ResultadoVentaDto>(
                TaskCreationOptions.RunContinuationsAsynchronously));
    }

    public async Task<ResultadoVentaDto?> EsperarAsync(
        string correlationId,
        TimeSpan limite,
        CancellationToken ct = default)
    {
        if (!_esperas.TryGetValue(correlationId, out TaskCompletionSource<ResultadoVentaDto>? espera))
        {
            return null;
        }

        using CancellationTokenSource tiempo = new(limite);
        using CancellationTokenSource enlace =
            CancellationTokenSource.CreateLinkedTokenSource(ct, tiempo.Token);

        try
        {
            return await espera.Task.WaitAsync(enlace.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    public void Completar(string correlationId, ResultadoVentaDto resultado)
    {
        if (_esperas.TryRemove(correlationId, out TaskCompletionSource<ResultadoVentaDto>? espera))
        {
            espera.TrySetResult(resultado);
        }
    }

    public void Olvidar(string correlationId)
    {
        _esperas.TryRemove(correlationId, out _);
    }
}
