using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;
using MicroServicioReportes.Aplicacion.Servicios;
using MicroServicioReportes.Dominio.Entidades;
using MicroServicioReportes.Dominio.Resultados;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroServicioReportes.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize]
public sealed class ReportesController : ControllerBase
{
    private readonly IFacturaService _facturaService;

    public ReportesController(IFacturaService facturaService)
    {
        _facturaService = facturaService;
    }

    /// <summary>Devuelve el comprobante (misma forma que ComprobanteVentaDto de Ventas).</summary>
    [HttpGet("comprobante/{idVenta:int}")]
    public async Task<IActionResult> ObtenerComprobante(
        int idVenta,
        CancellationToken ct = default)
    {
        Result<Factura> resultado =
            await _facturaService.ObtenerFacturaAsync(idVenta, ct);

        if (resultado.EsFallo)
        {
            return NotFound(new { exitoso = false, mensaje = resultado.Error });
        }

        ComprobanteVentaData comprobante = MapeoComprobante.ADto(resultado.Valor!);

        return Ok(new
        {
            exitoso = true,
            mensaje = "Comprobante obtenido correctamente.",
            comprobante
        });
    }

    /// <summary>Genera y devuelve el PDF del comprobante.</summary>
    [HttpGet("comprobante/{idVenta:int}/pdf")]
    public async Task<IActionResult> ObtenerPdf(
        int idVenta,
        CancellationToken ct = default)
    {
        Result<byte[]> resultado = await _facturaService.GenerarPdfAsync(idVenta, ct);

        if (resultado.EsFallo)
        {
            return NotFound(new { exitoso = false, mensaje = resultado.Error });
        }

        return File(resultado.Valor!, "application/pdf", $"Comprobante_{idVenta}.pdf");
    }

    /// <summary>Guarda/regenera el comprobante recibido explícitamente desde Ventas.</summary>
    [HttpPost("comprobante")]
    public async Task<IActionResult> GuardarComprobante(
        [FromBody] ComprobanteVentaData comprobante,
        CancellationToken ct = default)
    {
        string usuario = string.IsNullOrWhiteSpace(comprobante.NombreEmpleadoResponsable)
            ? "Sistema de ventas"
            : comprobante.NombreEmpleadoResponsable;

        Result resultado = await _facturaService.ProcesarVentaCompletadaAsync(
            comprobante, usuario, ct);

        if (resultado.EsFallo)
        {
            return BadRequest(new { exitoso = false, mensaje = resultado.Error });
        }

        return Ok(new { exitoso = true, mensaje = resultado.Mensaje });
    }
}
