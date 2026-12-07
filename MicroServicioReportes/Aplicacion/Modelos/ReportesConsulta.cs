namespace MicroServicioReportes.Aplicacion.Modelos;

public sealed record ProductoInventario(
    string Codigo, string Nombre, string? Descripcion, string Marca,
    string Categoria, decimal Precio, int Stock, bool Activo);

public sealed record VentaProducto(
    string Codigo, string Producto, int CantidadTotal, decimal TotalRecaudado);

public sealed record FiltroInventario(int StockMinimo, decimal PrecioMaximo, string FiltroTexto);
public sealed record FiltroEstadisticas(int CantidadMinima, string MetodoPago, string FiltroTexto);
public sealed record LineaInventario(
    string Codigo, string Producto, decimal Precio, string Descripcion,
    string Marca, string Categoria, int CantidadStock);
public sealed record LineaEstadistica(
    string Codigo, string Producto, int CantidadTotal, decimal TotalRecaudado, decimal Participacion);

public sealed record ReporteInventario(
    string Titulo, FiltroInventario Filtro, string GeneradoPor, string GeneradoPorCompleto,
    DateTime GeneradoEl, int TotalRegistros, int TotalStock, decimal PrecioPromedio,
    IReadOnlyList<LineaInventario> Lineas);

public sealed record ReporteEstadisticas(
    string Titulo, FiltroEstadisticas Filtro, string GeneradoPor, string GeneradoPorCompleto,
    DateTime GeneradoEl, int TotalProductos, int TotalUnidades, decimal TotalImporte,
    IReadOnlyList<LineaEstadistica> Filas);
