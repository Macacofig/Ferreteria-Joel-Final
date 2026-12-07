using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>
/// Registro en memoria de las ventas en curso. Permite que la petición HTTP
/// espere la respuesta de la saga orquestada (comunicación síncrona hacia la
/// UI) sin que la lógica de negocio dependa de RabbitMQ.
/// </summary>
public interface IEsperaSagas
{
    void Registrar(string correlationId);

    Task<ResultadoVentaDto?> EsperarAsync(
        string correlationId,
        TimeSpan limite,
        CancellationToken ct = default);

    void Completar(string correlationId, ResultadoVentaDto resultado);

    void Olvidar(string correlationId);
}
