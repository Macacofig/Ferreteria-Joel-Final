using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Http;

namespace FERRETERIA__Joel.Fachadas
{
    /// <summary>
    /// Fachada de anulación del frontend. Compone las operaciones del listado y
    /// delega en <see cref="VentasApiCliente"/>. La clave de idempotencia viaja
    /// al backend para que un reintento no anule dos veces la misma venta.
    /// </summary>
    public class FachadaAnulacion : IFachadaAnulacion
    {
        private readonly VentasApiCliente _api;
        private readonly IHttpContextAccessor _accesor;

        public FachadaAnulacion(
            VentasApiCliente api,
            IHttpContextAccessor accesor)
        {
            _api = api;
            _accesor = accesor;
        }

        public Task<List<VentaListadoApi>> ListarAsync(
            CancellationToken cancelacion = default) =>
            _api.ListarVentasAsync(ObtenerToken(), cancelacion);

        public Task<DetalleVentaApi?> ObtenerDetalleAsync(
            int idVenta,
            CancellationToken cancelacion = default) =>
            _api.ObtenerDetalleAsync(
                ObtenerToken(),
                idVenta,
                cancelacion);

        public Task<ResultadoVentaApi> AnularAsync(
            int idVenta,
            string motivo,
            string? claveIdempotencia = null,
            CancellationToken cancelacion = default) =>
            _api.AnularVentaAsync(
                ObtenerToken(),
                idVenta,
                motivo,
                claveIdempotencia,
                cancelacion);

        private string? ObtenerToken() =>
            _accesor.HttpContext?.Session.GetString(
                UsuariosApiCliente.ClaveSesionJwt);
    }
}
