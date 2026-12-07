using MicroServicioVentas.Dominio.Entidades;

namespace MicroServicioVentas.Dominio.Puertos;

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
