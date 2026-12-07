namespace MicroServicioReportes.Infraestructura.Integracion;

/// <summary>Incluye el cuerpo de la respuesta en el timeout de cada intento.</summary>
public sealed class BufferRespuestaReporteHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var respuesta = await base.SendAsync(request, cancellationToken);
        try
        {
            await respuesta.Content.LoadIntoBufferAsync(cancellationToken);
            return respuesta;
        }
        catch
        {
            respuesta.Dispose();
            throw;
        }
    }
}
