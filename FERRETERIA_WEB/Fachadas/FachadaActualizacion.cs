using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Http;

namespace FERRETERIA__Joel.Fachadas
{
    /// <summary>
    /// Fachada de consulta de stock del frontend. Delega en
    /// <see cref="VentasApiCliente"/> (Adapter) y adjunta el JWT de la sesión.
    /// No accede a la base de datos de Productos ni publica mensajes: la
    /// actualización de stock pertenece a la saga del backend.
    /// </summary>
    public class FachadaActualizacion : IFachadaActualizacion
    {
        private readonly VentasApiCliente _api;
        private readonly IHttpContextAccessor _accesor;

        public FachadaActualizacion(
            VentasApiCliente api,
            IHttpContextAccessor accesor)
        {
            _api = api;
            _accesor = accesor;
        }

        public Task<List<ProductoBusquedaApi>> BuscarProductosAsync(
            string termino,
            CancellationToken cancelacion = default) =>
            _api.BuscarProductosAsync(
                ObtenerToken(),
                termino,
                cancelacion);

        public Task<List<ProductoCatalogoApi>> ObtenerCatalogoAsync(
            bool soloActivos = false,
            CancellationToken cancelacion = default) =>
            _api.ObtenerCatalogoAsync(
                ObtenerToken(),
                soloActivos,
                cancelacion);

        private string? ObtenerToken() =>
            _accesor.HttpContext?.Session.GetString(
                UsuariosApiCliente.ClaveSesionJwt);
    }
}
