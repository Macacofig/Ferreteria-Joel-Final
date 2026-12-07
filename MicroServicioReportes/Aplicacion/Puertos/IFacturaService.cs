namespace MicroServicioReportes.Aplicacion.Puertos;

using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Dominio.Entidades;
using MicroServicioReportes.Dominio.Resultados;

public interface IFacturaService
{
    /// <summary>Procesa la información de una venta completada para generar la factura.</summary>
    Task<Result> ProcesarVentaCompletadaAsync(ComprobanteVentaData data, string usuario, CancellationToken ct = default);

    /// <summary>Obtiene los datos de una factura ya generada.</summary>
    Task<Result<Factura>> ObtenerFacturaAsync(int idVenta, CancellationToken ct = default);

    /// <summary>Genera y devuelve el PDF de la factura.</summary>
    Task<Result<byte[]>> GenerarPdfAsync(int idVenta, CancellationToken ct = default);
}
