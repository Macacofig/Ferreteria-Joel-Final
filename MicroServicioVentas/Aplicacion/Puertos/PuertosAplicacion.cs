using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Gateway de consulta/alta de clientes (MicroServicioClientes).</summary>
public interface IClientesConsulta
{
    Task<Result<IReadOnlyList<ClienteConsulta>>> BuscarAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<ClienteConsulta>> ObtenerAsync(
        int idCliente,
        string? token,
        CancellationToken ct = default);

    Task<Result<ClienteConsulta>> CrearAsync(
        DatosClienteNuevo datos,
        string? token,
        CancellationToken ct = default);
}

/// <summary>Gateway del catálogo (MicroServicioProductos).</summary>
public interface IProductosConsulta
{
    Task<Result<IReadOnlyList<ProductoConsulta>>> BuscarAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductoConsulta>>> CatalogoAsync(
        bool soloActivos,
        string? token,
        CancellationToken ct = default);

    Task<Result<ProductoConsulta>> ObtenerAsync(
        int idProducto,
        string? token,
        CancellationToken ct = default);
}

/// <summary>Gateway del microservicio de reportes para el comprobante.</summary>
public interface IReportesConsulta
{
    Task<ComprobanteVentaDto?> ObtenerComprobanteAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);

    Task<byte[]?> ObtenerComprobantePdfAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);

    /// <summary>
    /// Asegura que Reportes tenga el comprobante antes de responder a la UI.
    /// La generación automática también llega por el evento venta.completada;
    /// esta llamada evita la carrera entre el evento y la petición del PDF.
    /// </summary>
    Task<bool> GuardarComprobanteAsync(
        ComprobanteVentaDto comprobante,
        string? token,
        CancellationToken ct = default);
}

/// <summary>Publicador de mensajes hacia el exchange de la saga.</summary>
public interface IPublicadorSaga
{
    Task PublicarAsync(
        string routingKey,
        object mensaje,
        CancellationToken ct = default);
}

/// <summary>
/// Registro en memoria de las ventas en curso. Permite que la petición HTTP
/// espere la respuesta de la saga orquestada (comunicación síncrona hacia la
/// UI) sin que la lógica de negocio dependa de RabbitMQ.
/// </summary>
public interface IEsperaSagas
{
    void Registrar(string correlationId);

    Task<ResultadoVentaDto?> EsperarAsync(
        string correlationId,
        TimeSpan limite,
        CancellationToken ct = default);

    void Completar(string correlationId, ResultadoVentaDto resultado);

    void Olvidar(string correlationId);
}

/// <summary>Fachada de registro de venta (punto de entrada del proceso).</summary>
public interface IFachadaVenta
{
    Task<CalculoVentaDto> CalcularAsync(
        SolicitudVenta solicitud,
        string? token,
        CancellationToken ct = default);

    Task<ResultadoVentaDto> RegistrarAsync(
        SolicitudVenta solicitud,
        int idEmpleado,
        string nombreEmpleado,
        string? token,
        CancellationToken ct = default);
}

/// <summary>Fachada de actualización de stock: habla con Productos por mensajes.</summary>
public interface IFachadaActualizacion
{
    Task<Result> SolicitarDescuentoAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        CancellationToken ct = default);

    Task<Result> SolicitarRestauracionAsync(
        int idVenta,
        IReadOnlyList<LineaStock> lineas,
        string correlationId,
        CancellationToken ct = default);
}

/// <summary>Fachada de anulación de venta (saga independiente).</summary>
public interface IFachadaAnulacion
{
    Task<ResultadoVentaDto> AnularAsync(
        int idVenta,
        string motivo,
        int idEmpleado,
        string nombreEmpleado,
        string? token,
        CancellationToken ct = default);
}

/// <summary>Consultas de ventas, detalle y comprobante.</summary>
public interface IServicioVentas
{
    Task<Result<IReadOnlyList<VentaListadoDto>>> ListarAsync(
        CancellationToken ct = default);

    Task<Result<DetalleVentaDto>> ObtenerDetalleAsync(
        int idVenta,
        CancellationToken ct = default);

    Task<Result<ComprobanteVentaDto>> ObtenerComprobanteAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);

    Task<Result<byte[]>> ObtenerComprobantePdfAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default);
}

/// <summary>Orquestador de las sagas de registro y anulación.</summary>
public interface ISagaOrquestador
{
    Task IniciarRegistroAsync(
        MensajeSagaVenta mensaje,
        CancellationToken ct = default);

    Task IniciarAnulacionAsync(
        MensajeSagaVenta mensaje,
        CancellationToken ct = default);

    Task ProcesarStockAsync(
        EventoStockActualizado mensaje,
        CancellationToken ct = default);
}

/// <summary>
/// Cálculo de líneas, subtotal, descuentos y total. Concentra la evaluación de
/// las estrategias (Strategy) para que las fachadas no conozcan sus detalles.
/// </summary>
public interface ICalculadoraVenta
{
    CalculoVenta Calcular(IReadOnlyList<LineaCalculada> lineas);
}

/// <summary>
/// Casos de uso de integración que expone Ventas hacia el frontend para no
/// obligarlo a conocer las rutas internas de Clientes y Productos.
/// </summary>
public interface IServicioIntegracion
{
    Task<Result<IReadOnlyList<ClienteConsulta>>> BuscarClientesAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<ClienteConsulta>> CrearClienteAsync(
        DatosClienteNuevo datos,
        string? token,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductoConsulta>>> BuscarProductosAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductoConsulta>>> CatalogoProductosAsync(
        bool soloActivos,
        string? token,
        CancellationToken ct = default);
}
