namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Mensaje de arranque de una saga de venta/anulación.</summary>
public sealed class MensajeSagaVenta
{
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    public string CorrelationId { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string Tipo { get; set; } = string.Empty;
}
