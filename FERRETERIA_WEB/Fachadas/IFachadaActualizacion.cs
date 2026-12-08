using FERRETERIA__Joel.Servicios;

namespace FERRETERIA__Joel.Fachadas
{
    /// <summary>
    /// Fachada de disponibilidad de productos del proceso de venta. En la web
    /// solo compone la consulta que necesita la interfaz; la actualización
    /// real de stock la ejecuta el backend mediante RabbitMQ y Sagas.
    /// </summary>
    public interface IFachadaActualizacion
    {
        Task<List<ProductoBusquedaApi>> BuscarProductosAsync(
            string termino,
            CancellationToken cancelacion = default);

        Task<List<ProductoCatalogoApi>> ObtenerCatalogoAsync(
            bool soloActivos = false,
            CancellationToken cancelacion = default);
    }
}
