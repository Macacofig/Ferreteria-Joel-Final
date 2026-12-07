using MicroServicioVentas.Dominio.Entidades;

namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>Unidad de trabajo: agrupa venta, detalle, saga y outbox en un commit.</summary>
public interface IUnidadDeTrabajo
{
    Task IniciarAsync(CancellationToken ct = default);

    Task ConfirmarAsync(CancellationToken ct = default);

    Task RevertirAsync();
}

/// <summary>Puerto de salida para la tabla de negocio venta.</summary>
public interface IRepositorioVenta
{
    Task<int> InsertarAsync(
        Venta venta,
        IReadOnlyList<DetalleVenta> detalles,
        CancellationToken ct = default);

    Task AsignarCodigoAsync(int idVenta, string codigo, CancellationToken ct = default);

    Task<Venta?> ObtenerPorIdAsync(int idVenta, CancellationToken ct = default);

    Task<IReadOnlyList<Venta>> ListarAsync(CancellationToken ct = default);

    Task<IReadOnlyList<DetalleVenta>> ObtenerDetallesAsync(
        int idVenta,
        CancellationToken ct = default);

    Task<bool> MarcarCompletadaAsync(
        int idVenta,
        DateTime fecha,
        CancellationToken ct = default);

    Task<bool> MarcarAnuladaAsync(
        int idVenta,
        string motivo,
        int? idEmpleadoAnulacion,
        string? nombreEmpleadoAnulacion,
        DateTime fecha,
        CancellationToken ct = default);

    Task<bool> OutboxEstadoAsync(
        int idVenta,
        string estado,
        CancellationToken ct = default);
}

/// <summary>Puerto de salida para la tabla técnica Outbox.</summary>
public interface IRepositorioOutbox
{
    Task<long> InsertarAsync(EventoOutbox evento, CancellationToken ct = default);

    Task<IReadOnlyList<EventoOutbox>> ObtenerPendientesAsync(
        int maximo,
        CancellationToken ct = default);

    Task MarcarPublicadoAsync(long id, CancellationToken ct = default);

    /// <summary>Incrementa el contador y conserva el evento para reintentarlo.</summary>
    Task RegistrarIntentoFallidoAsync(
        long id,
        string error,
        int maximoIntentos,
        CancellationToken ct = default);
}

/// <summary>Puerto de salida para la persistencia del estado de las sagas.</summary>
public interface IRepositorioSaga
{
    Task<long> InsertarAsync(SagaState saga, CancellationToken ct = default);

    Task<SagaState?> ObtenerPorCorrelationAsync(
        string correlationId,
        CancellationToken ct = default);

    Task<SagaState?> ObtenerPorVentaYTipoAsync(
        int idVenta,
        string tipo,
        CancellationToken ct = default);

    Task ActualizarAsync(SagaState saga, CancellationToken ct = default);

    Task<IReadOnlyList<SagaState>> ObtenerPendientesAsync(
        DateTime anterioresA,
        CancellationToken ct = default);
}

/// <summary>
/// Puerto de idempotencia de los consumidores. La comprobación y el registro
/// se ejecutan dentro de la transacción del efecto, evitando duplicados por
/// entregas repetidas de RabbitMQ.
/// </summary>
public interface IRepositorioIdempotencia
{
    Task<bool> ExisteAsync(string clave, CancellationToken ct = default);

    Task RegistrarAsync(string clave, string tipoEvento, CancellationToken ct = default);
}

/// <summary>Identidad del empleado autenticado, resuelta desde el JWT.</summary>
public interface IContextoUsuario
{
    int? IdEmpleadoActual { get; }

    string NombreUsuarioActual { get; }
}
