using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace MicroServicioReportes.Infraestructura.Integracion;

public static class ResilienciaReportes
{
    public static void Configurar(HttpStandardResilienceOptions opciones)
    {
        opciones.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(12);
        opciones.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
        opciones.Retry.MaxRetryAttempts = 2;
        opciones.Retry.Delay = TimeSpan.FromMilliseconds(200);
        opciones.Retry.BackoffType = DelayBackoffType.Exponential;
        opciones.Retry.UseJitter = true;
        opciones.Retry.DisableForUnsafeHttpMethods();
        opciones.CircuitBreaker.FailureRatio = 0.5;
        opciones.CircuitBreaker.MinimumThroughput = 4;
        opciones.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        opciones.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);
    }
}
