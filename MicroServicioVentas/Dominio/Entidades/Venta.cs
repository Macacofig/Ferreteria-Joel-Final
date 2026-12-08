using MicroServicioVentas.Dominio.Constantes;

using MicroServicioVentas.Aplicacion.Utilidades;

namespace MicroServicioVentas.Dominio.Entidades;

/// <summary>
/// Cabecera de una venta. Conserva los campos del diseño original y añade
/// los datos de presentación (nombre/CI del cliente y nombre del empleado)
/// que en el monolito se resolvían con JOINs y que en microservicios se
/// guardan como instantánea para no depender de otras bases de datos.
/// </summary>
public sealed class Venta
{
    public int IdVenta { get; set; }

    public string? CodigoVenta { get; set; }

    public string EstadoVenta { get; set; } = EstadosVenta.Registrada;

    public int IdCliente { get; set; }

    public string NombreCliente { get; set; } = string.Empty;

    public string CiCliente { get; set; } = string.Empty;

    public string MetodoPago { get; set; } = "Efectivo";

    public string EstadoPago { get; set; } = MetodosPago.Pagado;

    /// <summary>Importe antes de descuentos.</summary>
    public decimal MontoSubtotal { get; set; }

    /// <summary>Importe total del descuento aplicado por la estrategia.</summary>
    public decimal MontoDescuento { get; set; }

    /// <summary>Descripción legible de la estrategia y condiciones aplicadas.</summary>
    public string? DescuentoDetalle { get; set; }

    public decimal MontoTotal { get; set; }

    public DateTime FechaRegistro { get; set; } = FechaBolivia.Ahora();

    public DateTime? FechaActualizacion { get; set; }

    public DateTime? FechaAnulacion { get; set; }

    public string? MotivoAnulacion { get; set; }

    public int? IdEmpleadoAnulacion { get; set; }

    public string? NombreEmpleadoAnulacion { get; set; }

    /// <summary>Auditoría estándar: id del empleado de la sesión.</summary>
    public int? UsuarioCreacion { get; set; }

    public int? UsuarioModificacion { get; set; }

    public int? UsuarioBaja { get; set; }

    public DateTime? FechaBaja { get; set; }

    public string NombreEmpleadoResponsable { get; set; } = string.Empty;

    /// <summary>
    /// Estado del proceso de venta (Pendiente/Completado/Cancelado). Es el
    /// campo <c>outbox_estado</c> solicitado; no sustituye a la tabla Outbox.
    /// </summary>
    public string OutboxEstado { get; set; } = EstadosOutboxVenta.Pendiente;
}
