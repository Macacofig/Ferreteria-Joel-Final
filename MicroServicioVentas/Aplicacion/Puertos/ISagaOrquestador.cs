using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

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
