namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Línea de un comando de stock.</summary>
public sealed class LineaStock
{
    public int IdProducto { get; set; }

    public int Cantidad { get; set; }
}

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

/// <summary>Evento final de la saga que consumen Reportes y otros interesados.</summary>
public sealed class EventoVentaFinalizada
{
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    public string CorrelationId { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string TipoEvento { get; set; } = string.Empty;

    public string ComprobanteJson { get; set; } = string.Empty;
}

/// <summary>Datos que la saga de anulación necesita para confirmar la baja.</summary>
public sealed class DatosAnulacion
{
    public string Motivo { get; set; } = string.Empty;

    public int IdEmpleado { get; set; }

    public string NombreEmpleado { get; set; } = string.Empty;
}
