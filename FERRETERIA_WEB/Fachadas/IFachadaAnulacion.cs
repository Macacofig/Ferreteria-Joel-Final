using FERRETERIA__Joel.Servicios;

namespace FERRETERIA__Joel.Fachadas
{
    /// <summary>
    /// Fachada de anulación del frontend. Expone el historial, el detalle y la
    /// anulación; la saga de restauración de stock se ejecuta en el backend.
    /// </summary>
    public interface IFachadaAnulacion
    {
        Task<List<VentaListadoApi>> ListarAsync(
            CancellationToken cancelacion = default);

        Task<DetalleVentaApi?> ObtenerDetalleAsync(
            int idVenta,
            CancellationToken cancelacion = default);

        Task<ResultadoVentaApi> AnularAsync(
            int idVenta,
            string motivo,
            string? claveIdempotencia = null,
            CancellationToken cancelacion = default);
    }
}
