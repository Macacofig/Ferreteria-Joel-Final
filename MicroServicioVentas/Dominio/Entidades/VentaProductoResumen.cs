namespace MicroServicioVentas.Dominio.Entidades;

public sealed record VentaProductoResumen(
    string Codigo, string Producto, int CantidadTotal, decimal TotalRecaudado);
