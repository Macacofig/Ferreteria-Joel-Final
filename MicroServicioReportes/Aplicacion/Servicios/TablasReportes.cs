using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;

namespace MicroServicioReportes.Aplicacion.Servicios;

public static class TablasReportes
{
    public static TablaReporte Crear(ReporteInventario r) => new(
        r.Titulo, r.Filtro.FiltroTexto, r.GeneradoPorCompleto, r.GeneradoEl,
        $"Productos: {r.TotalRegistros} | Stock: {r.TotalStock} | Precio promedio: Bs {r.PrecioPromedio:N2}",
        ["Código", "Producto", "Precio (Bs)", "Descripción", "Marca", "Categoría", "Stock"],
        r.Lineas.Select(l => new object[] { l.Codigo, l.Producto, l.Precio, l.Descripcion,
            l.Marca, l.Categoria, l.CantidadStock }).ToList());

    public static TablaReporte Crear(ReporteEstadisticas r) => new(
        r.Titulo, r.Filtro.FiltroTexto, r.GeneradoPorCompleto, r.GeneradoEl,
        $"Productos: {r.TotalProductos} | Unidades: {r.TotalUnidades} | Importe neto: Bs {r.TotalImporte:N2}",
        ["Código", "Producto", "Cantidad", "Recaudado (Bs)", "Participación (%)"],
        r.Filas.Select(l => new object[] { l.Codigo, l.Producto, l.CantidadTotal,
            l.TotalRecaudado, l.Participacion }).ToList());
}
