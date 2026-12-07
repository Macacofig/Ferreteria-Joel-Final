using System.Net;
using MicroServicioReportes.Infraestructura.Integracion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Xunit;

namespace MicroServicioReportes.Tests;

public sealed class ResilienciaTests
{
    private sealed class Transporte(Func<int, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        public int Intentos;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            responder(Interlocked.Increment(ref Intentos), ct);
    }

    private static ServiceProvider Crear(Transporte transporte, Action<HttpStandardResilienceOptions>? ajustar = null)
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddTransient<BufferRespuestaReporteHandler>();
        var cliente = servicios.AddHttpClient("prueba", h => h.BaseAddress = new Uri("http://prueba/"))
            .ConfigurePrimaryHttpMessageHandler(() => transporte);
        cliente.AddStandardResilienceHandler(o =>
        {
            ResilienciaReportes.Configurar(o);
            ajustar?.Invoke(o);
        });
        cliente.AddHttpMessageHandler<BufferRespuestaReporteHandler>();
        return servicios.BuildServiceProvider();
    }

    [Fact]
    public async Task RetryRecuperaDosFallosTransitorios()
    {
        var transporte = new Transporte((n, _) => Task.FromResult(new HttpResponseMessage(
            n < 3 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)));
        using var servicios = Crear(transporte);
        using var cliente = servicios.GetRequiredService<IHttpClientFactory>().CreateClient("prueba");
        using var respuesta = await cliente.GetAsync("reporte");
        Assert.True(respuesta.IsSuccessStatusCode);
        Assert.Equal(3, transporte.Intentos);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task NoReintentaErroresPermanentes(HttpStatusCode estado)
    {
        var transporte = new Transporte((_, _) => Task.FromResult(new HttpResponseMessage(estado)));
        using var servicios = Crear(transporte);
        using var cliente = servicios.GetRequiredService<IHttpClientFactory>().CreateClient("prueba");
        using var respuesta = await cliente.GetAsync("reporte");
        Assert.Equal(estado, respuesta.StatusCode);
        Assert.Equal(1, transporte.Intentos);
    }

    [Fact]
    public async Task CircuitBreakerCortaLlamadasTrasFallosRepetidos()
    {
        var transporte = new Transporte((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        using var servicios = Crear(transporte);
        using var cliente = servicios.GetRequiredService<IHttpClientFactory>().CreateClient("prueba");
        using var primera = await cliente.GetAsync("reporte"); // Tres intentos.
        await Assert.ThrowsAsync<BrokenCircuitException>(() => cliente.GetAsync("reporte")); // Abre al cuarto.
        int previos = transporte.Intentos;
        await Assert.ThrowsAsync<BrokenCircuitException>(() => cliente.GetAsync("reporte"));
        Assert.Equal(4, previos);
        Assert.Equal(previos, transporte.Intentos);
    }

    [Fact]
    public async Task TimeoutCancelaDependenciaLenta()
    {
        var transporte = new Transporte(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var servicios = Crear(transporte, o =>
        {
            o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(1);
            o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(4);
        });
        using var cliente = servicios.GetRequiredService<IHttpClientFactory>().CreateClient("prueba");
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => cliente.GetAsync("reporte"));
        Assert.InRange(transporte.Intentos, 1, 3);
    }

    [Fact]
    public async Task CancelacionDelUsuarioNoSeReintenta()
    {
        var transporte = new Transporte(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var servicios = Crear(transporte);
        using var cliente = servicios.GetRequiredService<IHttpClientFactory>().CreateClient("prueba");
        using var cancelacion = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cliente.GetAsync("reporte", cancelacion.Token));
        Assert.Equal(1, transporte.Intentos);
    }

    [Fact]
    public async Task CircuitBreakerPermiteRecuperacionDespuesDeLaPausa()
    {
        bool disponible = false;
        var transporte = new Transporte((_, _) => Task.FromResult(new HttpResponseMessage(
            disponible ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable)));
        using var servicios = Crear(transporte, o => o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(1));
        using var cliente = servicios.GetRequiredService<IHttpClientFactory>().CreateClient("prueba");
        using var primera = await cliente.GetAsync("reporte");
        await Assert.ThrowsAsync<BrokenCircuitException>(() => cliente.GetAsync("reporte"));
        disponible = true;
        await Task.Delay(TimeSpan.FromMilliseconds(1200));
        using var recuperada = await cliente.GetAsync("reporte");
        Assert.True(recuperada.IsSuccessStatusCode);
    }
}
