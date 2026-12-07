namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Evento final de la saga que consumen Reportes y otros interesados.</summary>
public sealed class EventoVentaFinalizada
{
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    public string CorrelationId { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string TipoEvento { get; set; } = string.Empty;

    public string ComprobanteJson { get; set; } = string.Empty;
}
