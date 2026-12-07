using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Dominio.Resultados;
using MicroServicioVentas.Infraestructura.Fabricas;
using MicroServicioVentas.Aplicacion.Utilidades;
using Microsoft.Extensions.Logging;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Fachada del proceso de anulación. Ejecuta una saga independiente: solicita
/// la restauración de stock a Productos y solo confirma la anulación lógica de
/// la venta cuando el participante responde correctamente.
/// </summary>
public sealed class FachadaAnulacion : IFachadaAnulacion
{
    private static readonly TimeSpan LimiteSaga = TimeSpan.FromSeconds(35);

    private readonly CreadorRepositorio<IRepositorioVenta> _creadorVentas;
    private readonly CreadorRepositorio<IRepositorioSaga> _creadorSagas;
    private readonly IFachadaActualizacion _actualizacion;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IEsperaSagas _esperas;
    private readonly ILogger<FachadaAnulacion> _logger;

    public FachadaAnulacion(
        CreadorRepositorio<IRepositorioVenta> creadorVentas,
        CreadorRepositorio<IRepositorioSaga> creadorSagas,
        IFachadaActualizacion actualizacion,
        IUnidadDeTrabajo unidad,
        IEsperaSagas esperas,
        ILogger<FachadaAnulacion> logger)
    {
        _creadorVentas = creadorVentas;
        _creadorSagas = creadorSagas;
        _actualizacion = actualizacion;
        _unidad = unidad;
        _esperas = esperas;
        _logger = logger;
    }

    public async Task<ResultadoVentaDto> AnularAsync(
        int idVenta,
        string motivo,
        int idEmpleado,
        string nombreEmpleado,
        string? token,
        CancellationToken ct = default)
    {
        string motivoNormalizado = (motivo ?? string.Empty).Trim();

        if (idVenta <= 0)
        {
            return Fallo("No se recibió una venta válida para anular.");
        }

        if (motivoNormalizado.Length < 4)
        {
            return Fallo("El motivo de anulación es obligatorio (mínimo 4 caracteres).");
        }

        if (motivoNormalizado.Length > 255)
        {
            return Fallo("El motivo de anulación no puede superar los 255 caracteres.");
        }

        if (idEmpleado <= 0)
        {
            return Fallo("No se pudo identificar al empleado que anula la venta.");
        }

        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        Venta? venta = await ventas.ObtenerPorIdAsync(idVenta, ct);

        if (venta is null)
        {
            return Fallo("La venta no existe.", TipoError.NoEncontrado);
        }

        if (string.Equals(
                venta.EstadoVenta,
                EstadosVenta.Anulada,
                StringComparison.OrdinalIgnoreCase))
        {
            return Fallo("La venta ya está anulada.", TipoError.Conflicto);
        }

        if (!string.Equals(
                venta.OutboxEstado,
                EstadosOutboxVenta.Completado,
                StringComparison.OrdinalIgnoreCase))
        {
            return Fallo(
                "La venta todavía no completó su registro; espere unos segundos.",
                TipoError.Conflicto);
        }

        IRepositorioSaga sagasConsulta = _creadorSagas.CrearRepositorio();
        SagaState? sagaExistente = await sagasConsulta.ObtenerPorVentaYTipoAsync(idVenta, TiposSaga.AnulacionVenta, ct);
        if (sagaExistente is not null &&
            (sagaExistente.Estado == EstadosSaga.Pendiente || sagaExistente.Estado == EstadosSaga.Compensando))
        {
            return Fallo(
                "Ya hay una anulación en proceso para esta venta. Espere unos segundos.",
                TipoError.Conflicto);
        }

        IReadOnlyList<DetalleVenta> detalles =
            await ventas.ObtenerDetallesAsync(idVenta, ct);

        if (detalles.Count == 0)
        {
            return Fallo(
                "La venta no tiene detalle de productos para restaurar.",
                TipoError.Conflicto);
        }

        List<LineaStock> lineas = detalles
            .Select(d => new LineaStock
            {
                IdProducto = d.IdProducto,
                Cantidad = d.Cantidad
            })
            .ToList();

        string correlationId = Guid.NewGuid().ToString("N");
        DateTime ahora = FechaBolivia.Ahora();

        _esperas.Registrar(correlationId);

        try
        {
            await _unidad.IniciarAsync(ct);

            IRepositorioVenta repoVentas = _creadorVentas.CrearRepositorio();
            IRepositorioSaga sagas = _creadorSagas.CrearRepositorio();

            bool marcada = await repoVentas.OutboxEstadoAsync(
                idVenta,
                EstadosOutboxVenta.Pendiente,
                ct);

            if (!marcada)
            {
                await _unidad.RevertirAsync();
                _esperas.Olvidar(correlationId);
                return Fallo("No se pudo preparar la anulación de la venta.");
            }

            await sagas.InsertarAsync(new SagaState
            {
                CorrelationId = correlationId,
                Tipo = TiposSaga.AnulacionVenta,
                Estado = EstadosSaga.Pendiente,
                PasoActual = PasosSaga.RestaurarStock,
                IdVenta = idVenta,
                Payload = JsonSerializer.Serialize(new DatosAnulacion
                {
                    Motivo = motivoNormalizado,
                    IdEmpleado = idEmpleado,
                    NombreEmpleado = nombreEmpleado
                }),
                FechaCreacion = ahora,
                FechaActualizacion = ahora
            }, ct);

            Result encolado = await _actualizacion.SolicitarRestauracionAsync(
                idVenta,
                lineas,
                correlationId,
                ct);

            if (encolado.EsFallo)
            {
                await _unidad.RevertirAsync();
                _esperas.Olvidar(correlationId);
                return Fallo(encolado.Error);
            }

            await _unidad.ConfirmarAsync(ct);
        }
        catch (Exception ex)
        {
            await _unidad.RevertirAsync();
            _esperas.Olvidar(correlationId);
            _logger.LogError(ex, "No se pudo iniciar la saga de anulación {IdVenta}", idVenta);
            return Fallo("No se pudo iniciar la anulación de la venta.");
        }

        ResultadoVentaDto? resultado =
            await _esperas.EsperarAsync(correlationId, LimiteSaga, ct);

        if (resultado is null)
        {
            return Fallo(
                "La saga de anulación no respondió a tiempo. La operación quedará " +
                "registrada para recuperación.");
        }

        return resultado;
    }

    private static ResultadoVentaDto Fallo(
        string mensaje,
        TipoError tipo = TipoError.Validacion) =>
        new()
        {
            Exito = false,
            Mensaje = mensaje
        };
}
