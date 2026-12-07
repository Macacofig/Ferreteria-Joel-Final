using System.Security.Claims;
using System.Text.Json;
using MicroServicioReportes.Aplicacion.Puertos;
using MicroServicioReportes.Aplicacion.Servicios;
using MicroServicioReportes.Infraestructura.Integracion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace MicroServicioReportes.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize]
public sealed class ConsultasReportesController(
    IReportesConsultaService servicio, IExportadorReportes exportador,
    ILogger<ConsultasReportesController> logger) : ControllerBase
{
    [HttpGet("ventas")]
    [HttpGet("ventas/{formato}")]
    public Task<IActionResult> Inventario(
        [FromQuery] int stockMinimo = 10, [FromQuery] decimal precioMaximo = 500,
        string? formato = null, CancellationToken ct = default) => EjecutarAsync(async () =>
    {
        if (!FormatoValido(formato)) return NotFound(new { mensaje = "Formato no disponible." });
        var r = await servicio.InventarioAsync(stockMinimo, precioMaximo, Usuario(), Nombre(), Token(), ct);
        return formato is null ? Ok(new { exito = true, reporte = r })
            : Descargar(TablasReportes.Crear(r), formato, "Inventario");
    }, ct);

    [HttpGet("estadisticas")]
    [HttpGet("estadisticas/{formato}")]
    public Task<IActionResult> Estadisticas(
        [FromQuery] int cantidadMinima = 3, [FromQuery] string metodoPago = "Efectivo",
        string? formato = null, CancellationToken ct = default) => EjecutarAsync(async () =>
    {
        if (!FormatoValido(formato)) return NotFound(new { mensaje = "Formato no disponible." });
        var r = await servicio.EstadisticasAsync(cantidadMinima, metodoPago, Usuario(), Nombre(), Token(), ct);
        return formato is null ? Ok(new { exito = true, reporte = r })
            : Descargar(TablasReportes.Crear(r), formato, "VentasPorProducto");
    }, ct);

    private static bool FormatoValido(string? formato) => formato is null or "pdf" or "excel";
    private string Usuario() => User.FindFirstValue("preferred_username") ?? "Usuario";
    private string Nombre() => User.FindFirstValue("name") ?? Usuario();
    private string Token() => Request.Headers.Authorization.ToString()["Bearer ".Length..];

    private IActionResult Descargar(TablaReporte tabla, string formato, string nombre) => formato == "pdf"
        ? File(exportador.Pdf(tabla), "application/pdf", $"{nombre}.pdf")
        : File(exportador.Excel(tabla), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{nombre}.xlsx");

    private async Task<IActionResult> EjecutarAsync(Func<Task<IActionResult>> accion, CancellationToken ct)
    {
        try { return await accion(); }
        catch (ArgumentException ex) { return BadRequest(new { mensaje = ex.Message }); }
        catch (BrokenCircuitException ex)
        {
            logger.LogWarning(ex, "Circuit Breaker abierto al generar reporte.");
            Response.Headers.RetryAfter = "15";
            return StatusCode(503, new { mensaje = "El servicio de origen no está disponible temporalmente. Intente nuevamente en unos segundos." });
        }
        catch (TimeoutRejectedException ex)
        {
            logger.LogWarning(ex, "Timeout al consultar el origen del reporte.");
            return StatusCode(504, new { mensaje = "El servicio de origen tardó demasiado en responder. Intente nuevamente." });
        }
        catch (DependenciaReporteException ex)
        {
            logger.LogWarning(ex, "El origen del reporte respondió HTTP {Estado}.", ex.Estado);
            int estado = ex.Estado is 401 or 403 ? ex.Estado : 502;
            return StatusCode(estado, new { mensaje = estado is 401 or 403
                ? "Su sesión no permite consultar este reporte. Vuelva a iniciar sesión."
                : "No se pudo obtener la información del servicio de origen." });
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "No se pudo conectar al origen del reporte.");
            return StatusCode(503, new { mensaje = "No se pudo conectar al servicio de origen. Intente nuevamente." });
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Respuesta inválida del origen del reporte.");
            return StatusCode(502, new { mensaje = "El servicio de origen devolvió información inválida." });
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return StatusCode(504, new { mensaje = "Se agotó el tiempo para generar el reporte." });
        }
    }
}
