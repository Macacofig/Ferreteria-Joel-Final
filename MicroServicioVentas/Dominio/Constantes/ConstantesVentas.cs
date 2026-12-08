namespace MicroServicioVentas.Dominio.Constantes;

/// <summary>
/// Estados comerciales de la venta (columna <c>EstadoVenta</c>). Se conservan
/// los valores del diseño original para que la UI siga mostrando
/// "Registrada"/"Anulada".
/// </summary>
public static class EstadosVenta
{
    public const string Pendiente = "Pendiente";
    public const string Registrada = "Registrada";
    public const string Anulada = "Anulada";

    public static bool EstaVigente(string estado) =>
        string.Equals(estado, Registrada, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Estados del campo <c>outbox_estado</c> de la tabla venta. Refleja el avance
/// de la transacción distribuida, no sustituye a la tabla técnica Outbox.
/// </summary>
public static class EstadosOutboxVenta
{
    public const string Pendiente = "Pendiente";
    public const string Completado = "Completado";
    public const string Cancelado = "Cancelado";
}

/// <summary>
/// Estados de la tabla técnica <c>idempotencia</c>. Permiten distinguir una
/// operación en curso de una ya confirmada, así como habilitar reintentos
/// cuando el intento anterior terminó con error de negocio.
/// </summary>
public static class EstadosIdempotencia
{
    public const string EnProceso = "EnProceso";
    public const string Completado = "Completado";
    public const string Pendiente = "Pendiente";
    public const string Fallido = "Fallido";
}

/// <summary>Estados de los registros de la tabla técnica Outbox.</summary>
public static class EstadosOutbox
{
    public const string Pendiente = "Pendiente";
    public const string Publicado = "Publicado";
    public const string Error = "Error";
}

/// <summary>Estados persistidos del orquestador de sagas.</summary>
public static class EstadosSaga
{
    public const string Pendiente = "Pendiente";
    public const string Completado = "Completado";
    public const string Cancelado = "Cancelado";
    public const string Compensando = "Compensando";
    public const string Error = "Error";
}

/// <summary>Tipos de saga que orquesta el microservicio de ventas.</summary>
public static class TiposSaga
{
    public const string RegistroVenta = "RegistroVenta";
    public const string AnulacionVenta = "AnulacionVenta";
}

/// <summary>Pasos lógicos de las sagas.</summary>
public static class PasosSaga
{
    public const string PublicarRegistro = "PublicarRegistro";
    public const string DescontarStock = "DescontarStock";
    public const string ConfirmarVenta = "ConfirmarVenta";
    public const string PublicarAnulacion = "PublicarAnulacion";
    public const string RestaurarStock = "RestaurarStock";
    public const string ConfirmarAnulacion = "ConfirmarAnulacion";
    public const string Compensar = "Compensar";
    public const string Finalizado = "Finalizado";
}

/// <summary>Nombres de eventos/comandos usados por las sagas.</summary>
public static class EventosSaga
{
    public const string VentaRegistrar = "venta.registrar";
    public const string VentaCompletada = "venta.completada";
    public const string VentaCancelar = "venta.cancelar";
    public const string VentaCancelada = "venta.cancelada";
    public const string ProductoDescontar = "producto.descontar";
    public const string ProductoRestaurar = "producto.restaurar";
    public const string ProductoActualizado = "producto.actualizado";
}

/// <summary>Nombres de las colas del exchange <c>ventascanal</c>.</summary>
public static class ColasSaga
{
    public const string Ventas = "ventaCola";
    public const string Productos = "productoCola";
    public const string Clientes = "clienteCola";
    public const string Usuarios = "usuarioCola";
    public const string Reportes = "reporteCola";
}

/// <summary>Nombre del exchange de la saga de ventas.</summary>
public static class ExchangeSaga
{
    public const string Nombre = "ventascanal";
}

/// <summary>Operaciones de stock que viajan en los mensajes de la saga.</summary>
public static class OperacionesStock
{
    public const string Descontar = "descontar";
    public const string Restaurar = "restaurar";
}

/// <summary>Roles del realm emitidos por Keycloak.</summary>
public static class RolesSistema
{
    public const string Administrador = "Administrador";
    public const string EmpleadoVenta = "EmpleadoVenta";
    public const string AdministradorOEmpleado = Administrador + "," + EmpleadoVenta;
    public const string Personal = Administrador + "," + EmpleadoVenta;
}

/// <summary>Métodos de pago aceptados por el sistema.</summary>
public static class MetodosPago
{
    public static readonly IReadOnlySet<string> Permitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Efectivo", "Tarjeta", "Transferencia", "QR"
    };

    public const string Pagado = "Pagado";
    public const string Pendiente = "Pendiente";
}
