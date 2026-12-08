using FERRETERIA__Joel.Dominio.Constantes;
using FERRETERIA__Joel.Fachadas;
using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FERRETERIA__Joel.Pages
{
    /// <summary>
    /// Catálogo de productos de solo consulta. La página delega en
    /// <see cref="IFachadaActualizacion"/>, que usa el Adapter HTTP con el JWT
    /// de la sesión; no consulta MySQL directamente.
    /// </summary>
    [Authorize(Roles = RolesSistema.Personal)]
    public class CatalogoProductosModel : PageModel
    {
        private readonly IFachadaActualizacion _fachadaActualizacion;
        private readonly ILogger<CatalogoProductosModel> _logger;

        public CatalogoProductosModel(
            IFachadaActualizacion fachadaActualizacion,
            ILogger<CatalogoProductosModel> logger)
        {
            _fachadaActualizacion = fachadaActualizacion;
            _logger = logger;
        }

        public List<ProductoCatalogoApi> Productos { get; set; } = new();

        public async Task OnGetAsync()
        {
            try
            {
                Productos = await _fachadaActualizacion.ObtenerCatalogoAsync(
                    soloActivos: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo cargar el catálogo de productos.");
                TempData["MensajeError"] =
                    "No se pudo cargar el catálogo de productos.";
                Productos = new List<ProductoCatalogoApi>();
            }
        }
    }
}
