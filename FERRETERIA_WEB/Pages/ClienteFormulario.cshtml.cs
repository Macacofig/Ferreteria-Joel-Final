using FERRETERIA__Joel.Dominio.Constantes;
using FERRETERIA__Joel.Ayudantes;
using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FERRETERIA__Joel.Pages
{
    /// <summary>
    /// Alta y edición de clientes en una sola página (la ruta lleva el id
    /// opcional). El front solo presenta el formulario: las validaciones y las
    /// reglas de negocio se aplican en MicroServicioClientes y sus mensajes se
    /// muestran junto a cada campo.
    /// </summary>
    [Authorize(Roles = RolesSistema.Personal)]
    public class ClienteFormularioModel : PageModel
    {
        private readonly IServicioClientes _api;
        private readonly AuditoriaApi _auditoria;
        private readonly ILogger<ClienteFormularioModel> _logger;

        public ClienteFormularioModel(
            IServicioClientes api,
            AuditoriaApi auditoria,
            ILogger<ClienteFormularioModel> logger)
        {
            _api = api;
            _auditoria = auditoria;
            _logger = logger;
        }

        [BindProperty]
        public ClienteSolicitudApi Solicitud { get; set; } = new();

        public int? IdCliente { get; private set; }

        public bool EsEdicion => IdCliente.HasValue;

        public string? MensajeGeneral { get; private set; }

        public Dictionary<string, string> ErroresCampo { get; private set; } =
            new(StringComparer.OrdinalIgnoreCase);

        public async Task<IActionResult> OnGetAsync(string? id)
        {
            ViewData["ActiveMenu"] = "Clientes";

            if (string.IsNullOrWhiteSpace(id))
            {
                return Page();
            }

            if (!TryDescifrarId(id, out int idCliente))
            {
                TempData["MensajeError"] = "El enlace de edición no es válido.";
                return RedirectToPage("/Clientes");
            }

            IdCliente = idCliente;

            try
            {
                RespuestaApi<ClienteApi> respuesta = await _api.ObtenerAsync(ObtenerToken(), idCliente);

                if (!respuesta.Exitoso || respuesta.Datos is null)
                {
                    TempData["MensajeError"] = string.IsNullOrWhiteSpace(respuesta.Mensaje)
                        ? "No se encontró el cliente solicitado."
                        : respuesta.Mensaje;
                    return RedirectToPage("/Clientes");
                }

                ClienteApi cliente = respuesta.Datos;

                Solicitud = new ClienteSolicitudApi
                {
                    Ci = cliente.Ci,
                    Extension = cliente.Extension,
                    Nombre = cliente.Nombre,
                    Apellido = cliente.Apellido,
                    Correo = cliente.Correo,
                    Telefono = cliente.Telefono,
                    Direccion = cliente.Direccion
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar el cliente {Id}.", idCliente);
                TempData["MensajeError"] = "No se pudo cargar el cliente. Inténtelo nuevamente.";
                return RedirectToPage("/Clientes");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? id)
        {
            ViewData["ActiveMenu"] = "Clientes";

            if (!string.IsNullOrWhiteSpace(id))
            {
                if (!TryDescifrarId(id, out int idCliente))
                {
                    TempData["MensajeError"] = "El enlace de edición no es válido.";
                    return RedirectToPage("/Clientes");
                }

                IdCliente = idCliente;
            }

            string operacion = IdCliente.HasValue
                ? AuditoriaApi.Actualizar
                : AuditoriaApi.Insertar;

            bool exitoso = false;
            int? idAfectado = IdCliente;

            try
            {
                string? token = ObtenerToken();

                RespuestaApi<ClienteApi> respuesta = IdCliente.HasValue
                    ? await _api.ActualizarAsync(token, IdCliente.Value, Solicitud)
                    : await _api.CrearAsync(token, Solicitud);

                if (respuesta.Exitoso)
                {
                    exitoso = true;
                    idAfectado = IdCliente ?? respuesta.Datos?.IdCliente;

                    await _auditoria.RegistrarAsync(
                        operacion,
                        AuditoriaApi.EntidadCliente,
                        idAfectado,
                        true);

                    TempData["Mensaje"] = respuesta.Mensaje;
                    return RedirectToPage("/Clientes");
                }

                MensajeGeneral = string.IsNullOrWhiteSpace(respuesta.Mensaje)
                    ? "No se pudo guardar el cliente."
                    : respuesta.Mensaje;

                ErroresCampo = new Dictionary<string, string>(
                    respuesta.ErroresCampo, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el cliente.");
                MensajeGeneral =
                    "No se pudo conectar con el servicio de clientes. Verifique que esté en ejecución.";
            }

            await _auditoria.RegistrarAsync(
                operacion,
                AuditoriaApi.EntidadCliente,
                idAfectado,
                exitoso);

            return Page();
        }

        private static bool TryDescifrarId(string token, out int id)
        {
            id = 0;
            string? texto = UrlProtector.Descifrar(token);

            return !string.IsNullOrWhiteSpace(texto)
                && int.TryParse(texto, out id)
                && id > 0;
        }

        private string? ObtenerToken() =>
            HttpContext.Session.GetString(UsuariosApiCliente.ClaveSesionJwt);
    }
}
