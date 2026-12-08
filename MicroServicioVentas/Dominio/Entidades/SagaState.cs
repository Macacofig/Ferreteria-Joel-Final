using MicroServicioVentas.Aplicacion.Utilidades;

namespace MicroServicioVentas.Dominio.Entidades;

/// <summary>
/// Estado persistido de una saga orquestada. Permite recuperar el proceso
/// después de una interrupción del servicio: se guarda el paso actual, el
/// correlativo y el payload necesario para reenviar el comando pendiente.
/// </summary>
public sealed class SagaState
{
    public long IdSaga { get; set; }

    public string CorrelationId { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    public string Estado { get; set; } = Dominio.Constantes.EstadosSaga.Pendiente;

    public string PasoActual { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string Payload { get; set; } = string.Empty;

    public int Intentos { get; set; }

    public string? UltimoError { get; set; }

    public DateTime FechaCreacion { get; set; } = FechaBolivia.Ahora();

    public DateTime FechaActualizacion { get; set; } = FechaBolivia.Ahora();
}
