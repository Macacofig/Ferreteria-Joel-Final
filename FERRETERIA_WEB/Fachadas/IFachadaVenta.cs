using FERRETERIA__Joel.Servicios;

namespace FERRETERIA__Joel.Fachadas
{
    /// <summary>
    /// Fachada principal del registro de venta en la web. Ofrece operaciones
    /// simples a las Razor Pages y delega la comunicación en el Adapter. La
    /// orquestación de la saga y la persistencia del estado permanecen en
    /// MicroServicioVentas.
    /// </summary>
    public interface IFachadaVenta
    {
        Task<List<ClienteBusquedaApi>> BuscarClientesAsync(
            string termino,
            CancellationToken cancelacion = default);

        Task<ResultadoVentaApi> CrearClienteAsync(
            CrearClienteApi solicitud,
            CancellationToken cancelacion = default);

        Task<List<ProductoBusquedaApi>> BuscarProductosAsync(
            string termino,
            CancellationToken cancelacion = default);

        Task<CalculoVentaApi> CalcularAsync(
            RegistrarVentaApi solicitud,
            CancellationToken cancelacion = default);

        Task<ResultadoVentaApi> RegistrarAsync(
            RegistrarVentaApi solicitud,
            CancellationToken cancelacion = default);

        Task<ComprobanteVentaApi?> ObtenerComprobanteAsync(
            int idVenta,
            CancellationToken cancelacion = default);

        Task<byte[]?> ObtenerComprobantePdfAsync(
            int idVenta,
            CancellationToken cancelacion = default);
    }
}
