namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>
/// Puerto de idempotencia de los consumidores. La comprobación y el registro
/// se ejecutan dentro de la transacción del efecto, evitando duplicados por
/// entregas repetidas de RabbitMQ.
/// </summary>
public interface IRepositorioIdempotencia
{
    Task<bool> ExisteAsync(string clave, CancellationToken ct = default);

    Task RegistrarAsync(string clave, string tipoEvento, CancellationToken ct = default);
}
