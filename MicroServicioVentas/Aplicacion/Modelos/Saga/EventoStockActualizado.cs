namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Respuesta que Productos publica al terminar un comando de stock.</summary>
public sealed class EventoStockActualizado
{
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    public string CorrelationId { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string Operacion { get; set; } = string.Empty;

    public bool Exito { get; set; }

    public string Mensaje { get; set; } = string.Empty;

    public string Idempotencia { get; set; } = string.Empty;
}
