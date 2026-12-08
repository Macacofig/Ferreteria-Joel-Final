using MicroServicioVentas.Aplicacion.Utilidades;

namespace MicroServicioVentas.Dominio.Entidades;

/// <summary>
/// Registro de la tabla técnica Outbox. El evento se guarda dentro de la misma
/// transacción local que la venta y un proceso posterior lo publica en
/// RabbitMQ; si la publicación falla queda disponible para reintentos.
/// </summary>
public sealed class EventoOutbox
{
    public long Id { get; set; }

    public string TipoEvento { get; set; } = string.Empty;

    public string RoutingKey { get; set; } = string.Empty;

    public string ContenidoEvento { get; set; } = string.Empty;

    public string Estado { get; set; } = Dominio.Constantes.EstadosOutbox.Pendiente;

    public DateTime FechaCreacion { get; set; } = FechaBolivia.Ahora();

    public DateTime? FechaPublicacion { get; set; }

    public int NumeroIntentos { get; set; }

    public string CorrelationId { get; set; } = string.Empty;

    public string? UltimoError { get; set; }
}
