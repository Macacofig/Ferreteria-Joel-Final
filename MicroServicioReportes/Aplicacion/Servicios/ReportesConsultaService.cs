using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;

namespace MicroServicioReportes.Aplicacion.Servicios;

public sealed class ReportesConsultaService(IFuenteInventario inventario, IFuenteVentas ventas)
    : IReportesConsultaService
{
    private static DateTime AhoraBolivia() => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/La_Paz"));

    public async Task<ReporteInventario> InventarioAsync(
        int stockMinimo, decimal precioMaximo, string usuario, string nombre,
        string token, CancellationToken ct)
    {
        if (stockMinimo < 0 || precioMaximo <= 0)
            throw new ArgumentException("El stock mínimo debe ser no negativo y el precio máximo mayor a cero.");

        var productos = await inventario.ObtenerAsync(token, ct);
        var lineas = productos.Where(p => p.Activo && p.Stock >= stockMinimo && p.Precio <= precioMaximo)
            .OrderBy(p => p.Codigo, StringComparer.Ordinal)
            .Select(p => new LineaInventario(p.Codigo, p.Nombre, p.Precio,
                p.Descripcion ?? "", p.Marca, p.Categoria, p.Stock)).ToList();
        return new ReporteInventario("Productos de stock estable y precio razonable",
            new(stockMinimo, precioMaximo,
                $"Stock >= {stockMinimo}; precio <= Bs {precioMaximo:0.00}. Solo productos activos."),
            usuario, nombre, AhoraBolivia(), lineas.Count, lineas.Sum(p => p.CantidadStock),
            lineas.Count == 0 ? 0 : Math.Round(lineas.Average(p => p.Precio), 2), lineas);
    }

    public async Task<ReporteEstadisticas> EstadisticasAsync(
        int cantidadMinima, string metodoPago, string usuario, string nombre,
        string token, CancellationToken ct)
    {
        string? metodo = new[] { "Efectivo", "Tarjeta", "Transferencia" }
            .FirstOrDefault(m => string.Equals(m, metodoPago?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (cantidadMinima < 0 || metodo is null)
            throw new ArgumentException("La cantidad debe ser no negativa y el medio de cobro válido.");

        var registros = await ventas.ObtenerAsync(cantidadMinima, metodo, token, ct);
        decimal total = registros.Sum(r => r.TotalRecaudado);
        var filas = registros.OrderByDescending(r => r.TotalRecaudado).ThenBy(r => r.Codigo)
            .Select(r => new LineaEstadistica(r.Codigo, r.Producto, r.CantidadTotal,
                r.TotalRecaudado, total == 0 ? 0 : Math.Round(r.TotalRecaudado / total * 100, 2)))
            .ToList();
        return new ReporteEstadisticas("Ventas por producto y medio de cobro",
            new(cantidadMinima, metodo,
                $"Cantidad por detalle > {cantidadMinima}; cobro: {metodo}. Solo ventas completadas y pagadas, sin anuladas. Importes netos de descuentos."),
            usuario, nombre, AhoraBolivia(), filas.Count, filas.Sum(r => r.CantidadTotal), total, filas);
    }
}
