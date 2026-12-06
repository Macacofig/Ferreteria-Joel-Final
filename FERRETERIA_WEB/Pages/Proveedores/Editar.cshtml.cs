using FERRETERIA__Joel.Dominio.Constantes;
using FERRETERIA__Joel.Ayudantes;
using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FERRETERIA__Joel.Pages.Proveedores;

[Authorize(Roles = RolesSistema.Administrador)]
public class EditarModel : PageModel
{
    private readonly IServicioProveedores _proveedores;
    private readonly AuditoriaApi _auditoria;
    private readonly ILogger<EditarModel> _logger;

    public EditarModel(
        IServicioProveedores proveedores,
        AuditoriaApi auditoria,
        ILogger<EditarModel> logger)
    {
        _proveedores = proveedores;
        _auditoria = auditoria;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public string? Id { get; set; }

    public int IdProveedor { get; private set; }

    [BindProperty]
    public ProveedorSolicitud Formulario { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(string id)
    {
        ViewData["ActiveMenu"] = "Proveedores";

        if (!TryDescifrarId(id, out int idProveedor))
        {
            TempData["MensajeError"] = "El enlace de edición no es válido.";
            return RedirectToPage("./Index");
        }

        Id = id;
        IdProveedor = idProveedor;
        return await CargarFormularioAsync(idProveedor, mostrarErrorComoTempData: true);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ViewData["ActiveMenu"] = "Proveedores";
        Formulario.NombreResponsable = ObtenerNombreResponsable();

        if (!TryDescifrarId(Id, out int idProveedor))
        {
            TempData["MensajeError"] = "El enlace de edición no es válido.";
            return RedirectToPage("./Index");
        }

        IdProveedor = idProveedor;

        try
        {
            var respuesta = await _proveedores.ActualizarAsync(ObtenerToken(), idProveedor, Formulario);
            if (respuesta.Exitoso)
            {
                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Actualizar,
                    AuditoriaApi.EntidadProveedor,
                    idProveedor,
                    true);

                TempData["Mensaje"] = string.IsNullOrWhiteSpace(respuesta.Mensaje)
                    ? "Proveedor actualizado correctamente."
                    : respuesta.Mensaje;
                return RedirectToPage("./Index");
            }

            AplicarErrores(respuesta);
            TempData["MensajeError"] = MensajeError(respuesta, "No se pudo actualizar el proveedor.");

            await _auditoria.RegistrarAsync(
                AuditoriaApi.Actualizar,
                AuditoriaApi.EntidadProveedor,
                idProveedor,
                false);

            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al actualizar proveedor {ProveedorId}.", idProveedor);
            TempData["MensajeError"] = "Ocurrió un error inesperado al actualizar el proveedor.";

            await _auditoria.RegistrarAsync(
                AuditoriaApi.Actualizar,
                AuditoriaApi.EntidadProveedor,
                idProveedor,
                false);

            return Page();
        }
    }

    private static bool TryDescifrarId(string? token, out int id)
    {
        id = 0;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        string? texto = UrlProtector.Descifrar(token);

        return !string.IsNullOrWhiteSpace(texto)
            && int.TryParse(texto, out id)
            && id > 0;
    }

    private async Task<IActionResult> CargarFormularioAsync(int id, bool mostrarErrorComoTempData)
    {
        try
        {
            var respuesta = await _proveedores.ObtenerAsync(ObtenerToken(), id);
            if (respuesta.Exitoso && respuesta.Datos is not null)
            {
                Formulario = new ProveedorSolicitud
                {
                    RazonSocial = respuesta.Datos.RazonSocial,
                    Nit = respuesta.Datos.Nit,
                    Contacto = respuesta.Datos.Contacto,
                    Telefono = respuesta.Datos.Telefono,
                    // Al editar, el responsable que se guardará es el usuario que realiza el cambio (desde la UI/sesión).
                    NombreResponsable = ObtenerNombreResponsable()
                };
                return Page();
            }

            string mensaje = MensajeError(respuesta, "No se pudo cargar los datos del proveedor.");
            if (mostrarErrorComoTempData)
            {
                TempData["MensajeError"] = mensaje;
                return RedirectToPage("./Index");
            }

            ModelState.AddModelError(string.Empty, mensaje);
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cargar proveedor {ProveedorId}.", id);
            if (mostrarErrorComoTempData)
            {
                TempData["MensajeError"] = "Ocurrió un error inesperado al cargar el proveedor.";
                return RedirectToPage("./Index");
            }

            ModelState.AddModelError(string.Empty, "Ocurrió un error inesperado al cargar el proveedor.");
            return Page();
        }
    }

    private void AplicarErrores(RespuestaApi<ProveedorDto> respuesta)
    {
        foreach (var kv in respuesta.ErroresCampo)
        {
            string clave = kv.Key switch
            {
                nameof(ProveedorDto.RazonSocial) => "Formulario.RazonSocial",
                nameof(ProveedorDto.Nit) => "Formulario.Nit",
                nameof(ProveedorDto.Contacto) => "Formulario.Contacto",
                nameof(ProveedorDto.Telefono) => "Formulario.Telefono",
                nameof(ProveedorDto.NombreResponsable) => "Formulario.NombreResponsable",
                _ => string.Empty
            };

            if (!string.IsNullOrWhiteSpace(clave))
            {
                ModelState.AddModelError(clave, kv.Value);
            }
            else
            {
                ModelState.AddModelError(string.Empty, kv.Value);
            }
        }
    }

    private string? ObtenerToken() => HttpContext.Session.GetString(UsuariosApiCliente.ClaveSesionJwt);

    private string ObtenerNombreResponsable()
        => User.FindFirst("NombreCompleto")?.Value
           ?? User.Identity?.Name
           ?? string.Empty;

    private static string MensajeError<T>(RespuestaApi<T> respuesta, string defecto)
    {
        if (!string.IsNullOrWhiteSpace(respuesta.Mensaje)) return respuesta.Mensaje;
        return respuesta.Errores.FirstOrDefault() ?? defecto;
    }
}
