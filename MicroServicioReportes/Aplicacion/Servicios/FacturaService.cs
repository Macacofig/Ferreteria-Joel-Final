namespace MicroServicioReportes.Aplicacion.Servicios;

using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;
using MicroServicioReportes.Dominio.Entidades;
using MicroServicioReportes.Dominio.Puertos;
using MicroServicioReportes.Dominio.Resultados;

public sealed class FacturaService : IFacturaService
{
    private readonly IFacturaRepository _repositorio;
    private readonly IFacturaPdfGenerator _pdfGenerator;

    public FacturaService(
        IFacturaRepository repositorio,
        IFacturaPdfGenerator pdfGenerator)
    {
        _repositorio = repositorio;
        _pdfGenerator = pdfGenerator;
    }

    public async Task<Result> ProcesarVentaCompletadaAsync(
        ComprobanteVentaData data,
        string usuario,
        CancellationToken ct = default)
    {
        if (await _repositorio.ExisteVenta(data.Venta.IdVenta, ct))
        {
            return Result.OkConMensaje("La factura para esta venta ya existe.");
        }

        var factura = new Factura
        {
            IdVenta = data.Venta.IdVenta,
            CodigoVenta = data.Venta.CodigoVenta,
            FechaGeneracion = DateTime.Now,
            UsuarioGeneracion = usuario,
            NombreCliente = data.NombreCliente,
            CiCliente = data.CiCliente,
            NombreEmpleadoResponsable = data.NombreEmpleadoResponsable,
            NombreEmpleadoAnulacion = data.NombreEmpleadoAnulacion,
            Subtotal = data.Venta.MontoSubtotal,
            Descuento = data.Venta.MontoDescuento,
            DescuentoDetalle = data.Venta.DescuentoDetalle,
            Total = data.Venta.MontoTotal,
            MetodoPago = data.Venta.MetodoPago,
            EstadoPago = data.Venta.EstadoPago,
            Lineas = data.Lineas.Select(l => new LineaFactura
            {
                NombreProducto = l.Nombre,
                CodigoProducto = l.Codigo,
                Unidad = l.Unidad,
                Cantidad = l.Cantidad,
                PrecioUnitario = l.Precio,
                Total = l.Total
            }).ToList()
        };

        await _repositorio.GuardarAsync(factura, ct);

        return Result.OkConMensaje("Factura generada con éxito.");
    }

    public async Task<Result<Factura>> ObtenerFacturaAsync(
        int idVenta,
        CancellationToken ct = default)
    {
        var factura = await _repositorio.ObtenerPorIdVentaAsync(idVenta, ct);

        return factura is null
            ? Result.Fallo<Factura>("No se encontró la factura para esta venta.")
            : Result.Ok(factura);
    }

    public async Task<Result<byte[]>> GenerarPdfAsync(
        int idVenta,
        CancellationToken ct = default)
    {
        var factura = await _repositorio.ObtenerPorIdVentaAsync(idVenta, ct);

        if (factura is null)
        {
            return Result.Fallo<byte[]>("No se encontró la factura para esta venta.");
        }

        try
        {
            var pdf = _pdfGenerator.Generar(factura);
            return Result.Ok(pdf);
        }
        catch (Exception ex)
        {
            return Result.Fallo<byte[]>(
                $"Error al generar el PDF: {ex.Message}",
                TipoError.Persistencia);
        }
    }
}

