using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Http;

namespace FERRETERIA__Joel.Fachadas
{
    /// <summary>
    /// Fachada de registro de venta del frontend. Coordina las consultas de
    /// clientes, la disponibilidad de productos (a través de
    /// <see cref="IFachadaActualizacion"/>) y el envío de la venta al Adapter.
    /// El JWT se toma de la sesión de servidor, nunca del navegador.
    /// </summary>
    public class FachadaVenta : IFachadaVenta
    {
        private readonly VentasApiCliente _api;
        private readonly IFachadaActualizacion _actualizacion;
        private readonly IHttpContextAccessor _accesor;

        public FachadaVenta(
            VentasApiCliente api,
            IFachadaActualizacion actualizacion,
            IHttpContextAccessor accesor)
        {
            _api = api;
            _actualizacion = actualizacion;
            _accesor = accesor;
        }

        public Task<List<ClienteBusquedaApi>> BuscarClientesAsync(
            string termino,
            CancellationToken cancelacion = default) =>
            _api.BuscarClientesAsync(
                ObtenerToken(),
                termino,
                cancelacion);

        public Task<ResultadoVentaApi> CrearClienteAsync(
            CrearClienteApi solicitud,
            CancellationToken cancelacion = default) =>
            _api.CrearClienteAsync(
                ObtenerToken(),
                solicitud,
                cancelacion);

        public Task<List<ProductoBusquedaApi>> BuscarProductosAsync(
            string termino,
            CancellationToken cancelacion = default) =>
            _actualizacion.BuscarProductosAsync(termino, cancelacion);

        public Task<CalculoVentaApi> CalcularAsync(
            RegistrarVentaApi solicitud,
            CancellationToken cancelacion = default) =>
            _api.CalcularVentaAsync(
                ObtenerToken(),
                solicitud,
                cancelacion);

        public Task<ResultadoVentaApi> RegistrarAsync(
            RegistrarVentaApi solicitud,
            CancellationToken cancelacion = default) =>
            _api.RegistrarVentaAsync(
                ObtenerToken(),
                solicitud,
                cancelacion);

        public Task<ComprobanteVentaApi?> ObtenerComprobanteAsync(
            int idVenta,
            CancellationToken cancelacion = default) =>
            _api.ObtenerComprobanteAsync(
                ObtenerToken(),
                idVenta,
                cancelacion);

        public Task<byte[]?> ObtenerComprobantePdfAsync(
            int idVenta,
            CancellationToken cancelacion = default) =>
            _api.ObtenerComprobantePdfAsync(
                ObtenerToken(),
                idVenta,
                cancelacion);

        private string? ObtenerToken() =>
            _accesor.HttpContext?.Session.GetString(
                UsuariosApiCliente.ClaveSesionJwt);
    }
}
