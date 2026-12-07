namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Publicador de mensajes hacia el exchange de la saga.</summary>
public interface IPublicadorSaga
{
    Task PublicarAsync(
        string routingKey,
        object mensaje,
        CancellationToken ct = default);
}
