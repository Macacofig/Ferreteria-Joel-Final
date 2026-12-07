namespace MicroServicioReportes.Dominio.Puertos;

using MicroServicioReportes.Dominio.Entidades;

/// <summary>Puerto para la persistencia de facturas.</summary>
public interface IFacturaRepository
{
    Task<int> GuardarAsync(Factura factura, CancellationToken ct = default);
    Task<int> GuardarOActualizarAsync(Factura factura, CancellationToken ct = default);
    Task<Factura?> ObtenerPorIdVentaAsync(int idVenta, CancellationToken ct = default);
    Task<bool> ExisteVenta(int idVenta, CancellationToken ct = default);
}
