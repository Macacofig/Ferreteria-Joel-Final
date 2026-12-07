namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Comando que viaja de Ventas a Productos para descontar/restaurar stock.</summary>
public sealed class EventoStock
{
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    public string CorrelationId { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string Operacion { get; set; } = string.Empty;

    /// <summary>Clave idempotente estable por venta y operación.</summary>
    public string Idempotencia { get; set; } = string.Empty;

    public List<LineaStock> Lineas { get; set; } = new();
}
