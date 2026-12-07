using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Dominio.Entidades;

namespace MicroServicioReportes.Aplicacion.Servicios;

/// <summary>Traduce la factura persistida a la forma ComprobanteVentaDto de Ventas.</summary>
public static class MapeoComprobante
{
    public static ComprobanteVentaData ADto(Factura factura) => new()
    {
        Venta = new VentaDto
        {
            IdVenta = factura.IdVenta,
            CodigoVenta = factura.CodigoVenta,
            EstadoVenta = "Registrada",
            MetodoPago = factura.MetodoPago,
            EstadoPago = factura.EstadoPago,
            MontoSubtotal = factura.Subtotal,
            MontoDescuento = factura.Descuento,
            DescuentoDetalle = factura.DescuentoDetalle,
            MontoTotal = factura.Total,
            FechaRegistro = factura.FechaGeneracion
        },
        NombreCliente = factura.NombreCliente,
        CiCliente = factura.CiCliente,
        NombreEmpleadoResponsable = factura.NombreEmpleadoResponsable,
        NombreEmpleadoAnulacion = factura.NombreEmpleadoAnulacion,
        Lineas = factura.Lineas.Select(l => new LineaVentaDto
        {
            Nombre = l.NombreProducto,
            Codigo = l.CodigoProducto,
            Unidad = l.Unidad,
            Cantidad = l.Cantidad,
            Precio = l.PrecioUnitario,
            Total = l.Total
        }).ToList()
    };
}
