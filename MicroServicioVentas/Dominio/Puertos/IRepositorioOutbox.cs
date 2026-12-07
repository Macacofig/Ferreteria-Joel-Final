using MicroServicioVentas.Dominio.Entidades;

namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>Puerto de salida para la tabla técnica Outbox.</summary>
public interface IRepositorioOutbox
{
    Task<long> InsertarAsync(EventoOutbox evento, CancellationToken ct = default);

    Task<IReadOnlyList<EventoOutbox>> ObtenerPendientesAsync(
        int maximo,
        CancellationToken ct = default);

    Task MarcarPublicadoAsync(long id, CancellationToken ct = default);

    /// <summary>Incrementa el contador y conserva el evento para reintentarlo.</summary>
    Task RegistrarIntentoFallidoAsync(
        long id,
        string error,
        int maximoIntentos,
        CancellationToken ct = default);
}
