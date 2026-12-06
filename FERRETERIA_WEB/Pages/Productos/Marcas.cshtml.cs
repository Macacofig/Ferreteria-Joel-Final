using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FERRETERIA__Joel.Pages.Productos;

/// <summary>
/// Gestión de marcas en una sola vista. El alta y la edición se resuelven en
/// un modal de la propia página; la baja lógica y el listado siguen pasando
/// siempre por el Adapter del microservicio de productos. Los mensajes del
/// Result se muestran tal cual dentro del modal cuando falla el guardado.
/// </summary>
[Authorize]
public sealed class MarcasModel : PageModel
{
    private readonly ICatalogoConsulta _catalogo;
    private readonly ICatalogoComandos _comandos;
    private readonly AuditoriaApi _auditoria;
    private readonly ILogger<MarcasModel> _logger;

    public MarcasModel(
        ICatalogoConsulta catalogo,
        ICatalogoComandos comandos,
        AuditoriaApi auditoria,
        ILogger<MarcasModel> logger)
    {
        _catalogo = catalogo;
        _comandos = comandos;
        _auditoria = auditoria;
        _logger = logger;
    }

    [BindProperty]
    public GuardarMarcaApi Solicitud { get; set; } = new();

    /// <summary>Identificador en edición; vacío indica alta.</summary>
    [BindProperty]
    public short? IdEditar { get; set; }

    public List<MarcaApi> Marcas { get; set; } = new();

    /// <summary>Reabre el modal tras una validación fallida.</summary>
    public bool AbrirModal { get; private set; }

    /// <summary>Mensaje exacto devuelto por la API cuando falla el guardado.</summary>
    public string? ErrorModal { get; private set; }

    public string? Error { get; private set; }

    public async Task OnGetAsync()
    {
        ViewData["ActiveMenu"] = "Productos";
        await CargarAsync();
    }

    public async Task<IActionResult> OnPostGuardarAsync(
        CancellationToken cancelacion = default)
    {
        ViewData["ActiveMenu"] = "Productos";

        if (!ModelState.IsValid)
        {
            ErrorModal = PrimerErrorDeValidacion();
            AbrirModal = true;
            await CargarAsync(cancelacion);
            return Page();
        }

        try
        {
            if (IdEditar.HasValue)
            {
                ResultadoApi<MensajeApi> resultado =
                    await _comandos.ActualizarMarcaAsync(
                        IdEditar.Value, Solicitud, cancelacion);

                if (resultado.Exitoso)
                {
                    await _auditoria.RegistrarAsync(
                        AuditoriaApi.Actualizar,
                        AuditoriaApi.EntidadMarca,
                        IdEditar.Value,
                        true);

                    TempData["Mensaje"] = resultado.Mensaje;
                    return RedirectToPage();
                }

                ErrorModal = resultado.Mensaje;

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Actualizar,
                    AuditoriaApi.EntidadMarca,
                    IdEditar.Value,
                    false);
            }
            else
            {
                ResultadoApi<CrearMarcaRespuestaApi> resultado =
                    await _comandos.CrearMarcaAsync(Solicitud, cancelacion);

                if (resultado.Exitoso)
                {
                    await _auditoria.RegistrarAsync(
                        AuditoriaApi.Insertar,
                        AuditoriaApi.EntidadMarca,
                        resultado.Datos?.IdMarca,
                        true);

                    TempData["Mensaje"] = resultado.Mensaje;
                    return RedirectToPage();
                }

                ErrorModal = resultado.Mensaje;

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadMarca,
                    null,
                    false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar la marca.");
            ErrorModal = IdEditar.HasValue
                ? "No se pudo completar la edición. Inténtalo nuevamente."
                : "No se pudo completar el alta. Inténtalo nuevamente.";

            await _auditoria.RegistrarAsync(
                IdEditar.HasValue ? AuditoriaApi.Actualizar : AuditoriaApi.Insertar,
                AuditoriaApi.EntidadMarca,
                IdEditar.HasValue ? IdEditar.Value : null,
                false);
        }

        AbrirModal = true;
        await CargarAsync(cancelacion);
        return Page();
    }

    public async Task<IActionResult> OnPostRefrescarAsync(
        CancellationToken cancelacion = default)
    {
        ViewData["ActiveMenu"] = "Productos";
        await CargarAsync(cancelacion);
        return Page();
    }

    /// <summary>Da de baja la marca previa confirmación en el modal.</summary>
    public async Task<IActionResult> OnPostEliminarAsync(
        short idMarca,
        CancellationToken cancelacion = default)
    {
        bool exitoso = false;
        try
        {
            ResultadoApi<MensajeApi> resultado =
                await _comandos.DarDeBajaMarcaAsync(idMarca, cancelacion);

            exitoso = resultado.Exitoso;
            if (resultado.Exitoso)
            {
                TempData["Mensaje"] = resultado.Mensaje;
            }
            else
            {
                TempData["MensajeError"] = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al dar de baja la marca {Id}.", idMarca);
            TempData["MensajeError"] =
                "No se pudo completar la eliminación. Inténtalo nuevamente.";
        }

        await _auditoria.RegistrarAsync(
            AuditoriaApi.Eliminar,
            AuditoriaApi.EntidadMarca,
            idMarca,
            exitoso);

        return RedirectToPage();
    }

    /// <summary>Reactiva una marca dada de baja.</summary>
    public async Task<IActionResult> OnPostReactivarAsync(
        short idMarca,
        CancellationToken cancelacion = default)
    {
        bool exitoso = false;
        try
        {
            ResultadoApi<MensajeApi> resultado =
                await _comandos.ReactivarMarcaAsync(idMarca, cancelacion);

            exitoso = resultado.Exitoso;
            if (resultado.Exitoso)
            {
                TempData["Mensaje"] = resultado.Mensaje;
            }
            else
            {
                TempData["MensajeError"] = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al reactivar la marca {Id}.", idMarca);
            TempData["MensajeError"] =
                "No se pudo reactivar la marca. Inténtalo nuevamente.";
        }

        await _auditoria.RegistrarAsync(
            AuditoriaApi.Actualizar,
            AuditoriaApi.EntidadMarca,
            idMarca,
            exitoso);

        return RedirectToPage();
    }

    private async Task CargarAsync(CancellationToken cancelacion = default)
    {
        try
        {
            ResultadoApi<List<MarcaApi>> respuesta =
                await _catalogo.ListarMarcasAsync(incluirInactivos: true, cancelacion);

            if (respuesta.Exitoso && respuesta.Datos is not null)
            {
                Marcas = respuesta.Datos;
            }
            else
            {
                TempData["MensajeError"] = string.IsNullOrWhiteSpace(respuesta.Mensaje)
                    ? "No se pudo cargar el listado de marcas."
                    : respuesta.Mensaje;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al listar las marcas.");
            TempData["MensajeError"] =
                "No se pudo cargar el listado de marcas.";
        }
    }

    private string? PrimerErrorDeValidacion() =>
        ModelState.Values
            .SelectMany(entrada => entrada.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(mensaje => !string.IsNullOrWhiteSpace(mensaje));
}
