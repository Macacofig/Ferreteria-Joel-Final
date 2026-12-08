using MicroServicioVentas.Dominio.Entidades;

namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>
/// Puerto de idempotencia de los casos de uso y de los consumidores. La
/// comprobación y el registro se ejecutan dentro de la transacción del efecto,
/// evitando duplicados por reintentos de red, doble clic o entregas repetidas
/// de RabbitMQ. La respuesta final se conserva para reproducirla.
/// </summary>
public interface IRepositorioIdempotencia
{
    Task<bool> ExisteAsync(string clave, CancellationToken ct = default);

    Task<RegistroIdempotencia?> ObtenerAsync(
        string clave,
        CancellationToken ct = default);

    /// <summary>
    /// Intenta reservar la clave de forma atómica. Devuelve <c>true</c> solo
    /// si esta ejecución insertó la fila; <c>false</c> si ya existía.
    /// </summary>
    Task<bool> RegistrarSiNoExisteAsync(
        string clave,
        string tipoEvento,
        CancellationToken ct = default);

    /// <summary>
    /// Reclama la clave para el intento actual. Inserta la fila si no existe o
    /// reutiliza un registro fallido/abandonado, de forma atómica. Devuelve
    /// <c>false</c> cuando otro intento sigue en curso o ya finalizó.
    /// </summary>
    Task<bool> ReclamarAsync(
        string clave,
        string tipoEvento,
        TimeSpan vigenciaEnProceso,
        CancellationToken ct = default);

    /// <summary>Actualiza el estado y la respuesta serializada de la operación.</summary>
    Task ActualizarResultadoAsync(
        string clave,
        string estado,
        string? respuesta,
        CancellationToken ct = default);

    Task RegistrarAsync(
        string clave,
        string tipoEvento,
        CancellationToken ct = default);
}
