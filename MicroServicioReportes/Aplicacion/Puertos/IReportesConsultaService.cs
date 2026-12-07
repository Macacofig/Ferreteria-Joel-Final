using MicroServicioReportes.Aplicacion.Modelos;

namespace MicroServicioReportes.Aplicacion.Puertos;

public interface IReportesConsultaService
{
    Task<ReporteInventario> InventarioAsync(
        int stockMinimo, decimal precioMaximo, string usuario, string nombre,
        string token, CancellationToken ct);
    Task<ReporteEstadisticas> EstadisticasAsync(
        int cantidadMinima, string metodoPago, string usuario, string nombre,
        string token, CancellationToken ct);
}
