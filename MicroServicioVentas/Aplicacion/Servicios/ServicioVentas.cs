using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Dominio.Resultados;
using MicroServicioVentas.Infraestructura.Fabricas;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Consultas de ventas, detalle y comprobante. El comprobante se sirve desde
/// MicroServicioReportes; si Reportes aún no terminó de consumir el evento, se
/// arma una vista de respaldo con los datos persistidos en Ventas para no
/// romper la experiencia de la UI.
/// </summary>
public sealed class ServicioVentas : IServicioVentas
{
    private readonly CreadorRepositorio<IRepositorioVenta> _creadorVentas;
    private readonly IReportesConsulta _reportes;

    public ServicioVentas(
        CreadorRepositorio<IRepositorioVenta> creadorVentas,
        IReportesConsulta reportes)
    {
        _creadorVentas = creadorVentas;
        _reportes = reportes;
    }

    public async Task<Result<IReadOnlyList<VentaListadoDto>>> ListarAsync(
        CancellationToken ct = default)
    {
        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        IReadOnlyList<Venta> registros = await ventas.ListarAsync(ct);

        IReadOnlyList<VentaListadoDto> listado = registros
            .Select(v => new VentaListadoDto
            {
                Venta = MapeoVentas.ADto(v),
                NombreCliente = v.NombreCliente
            })
            .ToList();

        return Result.OkConMensaje(
            listado,
            $"Se encontraron {listado.Count} venta(s).");
    }

    public async Task<Result<IReadOnlyList<VentaProductoResumen>>> ResumirPorProductoAsync(
        int cantidadMinima, string metodoPago, CancellationToken ct = default)
    {
        string? metodo = new[] { "Efectivo", "Tarjeta", "Transferencia" }
            .FirstOrDefault(m => string.Equals(m, metodoPago?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (cantidadMinima < 0 || metodo is null)
            return Result.Fallo<IReadOnlyList<VentaProductoResumen>>(
                "La cantidad debe ser no negativa y el medio de cobro válido.");

        return Result.Ok(await _creadorVentas.CrearRepositorio()
            .ResumirPorProductoAsync(cantidadMinima, metodo, ct));
    }

    public async Task<Result<DetalleVentaDto>> ObtenerDetalleAsync(
        int idVenta,
        CancellationToken ct = default)
    {
        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        Venta? venta = await ventas.ObtenerPorIdAsync(idVenta, ct);

        if (venta is null)
        {
            return Result.Fallo<DetalleVentaDto>(
                "La venta no existe.",
                TipoError.NoEncontrado);
        }

        IReadOnlyList<DetalleVenta> detalles =
            await ventas.ObtenerDetallesAsync(idVenta, ct);

        return Result.Ok(new DetalleVentaDto
        {
            CodigoVenta = venta.CodigoVenta,
            EstadoVenta = venta.EstadoVenta,
            MetodoPago = venta.MetodoPago,
            EstadoPago = venta.EstadoPago,
            Fecha = venta.FechaRegistro,
            MontoSubtotal = venta.MontoSubtotal,
            MontoDescuento = venta.MontoDescuento,
            DescuentoDetalle = venta.DescuentoDetalle,
            Total = venta.MontoTotal,
            MotivoAnulacion = venta.MotivoAnulacion,
            NombreCliente = venta.NombreCliente,
            CiCliente = venta.CiCliente,
            NombreEmpleadoResponsable = venta.NombreEmpleadoResponsable,
            NombreEmpleadoAnulacion = venta.NombreEmpleadoAnulacion,
            Lineas = detalles.Select(MapeoVentas.ALineaDto).ToList()
        });
    }

    public async Task<Result<ComprobanteVentaDto>> ObtenerComprobanteAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default)
    {
        IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
        Venta? venta = await ventas.ObtenerPorIdAsync(idVenta, ct);

        ComprobanteVentaDto? comprobante =
            await _reportes.ObtenerComprobanteAsync(idVenta, token, ct);

        if (comprobante is not null)
        {
            // La factura de Reportes es la foto del momento de la venta. Si la
            // venta fue anulada después, la vista previa debe reflejar el estado actual.
            if (venta is not null && !EstadosVenta.EstaVigente(venta.EstadoVenta))
            {
                IReadOnlyList<DetalleVenta> detalles =
                    await ventas.ObtenerDetallesAsync(idVenta, ct);

                ComprobanteVentaDto actualizado = ConstruirComprobante(venta, detalles);
                // Mejor esfuerzo: sincronizar el comprobante anulado en Reportes.
                await _reportes.GuardarComprobanteAsync(actualizado, token, ct);
                return Result.Ok(actualizado);
            }

            return Result.Ok(comprobante);
        }

        if (venta is null)
        {
            return Result.Fallo<ComprobanteVentaDto>(
                "La venta no existe.",
                TipoError.NoEncontrado);
        }

        IReadOnlyList<DetalleVenta> lineas =
            await ventas.ObtenerDetallesAsync(idVenta, ct);

        ComprobanteVentaDto respaldo = ConstruirComprobante(venta, lineas);
        // Si el evento asíncrono no creó el comprobante, lo registramos bajo demanda.
        await _reportes.GuardarComprobanteAsync(respaldo, token, ct);
        return Result.Ok(respaldo);
    }

    public async Task<Result<byte[]>> ObtenerComprobantePdfAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default)
    {
        byte[]? pdf =
            await _reportes.ObtenerComprobantePdfAsync(idVenta, token, ct);

        if (pdf is null || pdf.Length == 0)
        {
            // Respaldo: crear/actualizar comprobante desde Ventas y reintentar PDF.
            Result<ComprobanteVentaDto> comprobante = await ObtenerComprobanteAsync(idVenta, token, ct);
            if (!comprobante.EsFallo && comprobante.Valor is not null)
            {
                await _reportes.GuardarComprobanteAsync(comprobante.Valor, token, ct);
                pdf = await _reportes.ObtenerComprobantePdfAsync(idVenta, token, ct);
            }
        }

        if (pdf is null || pdf.Length == 0)
        {
            return Result.Fallo<byte[]>(
                "El comprobante todavía no está disponible en el servicio de reportes.",
                TipoError.NoEncontrado);
        }

        return Result.Ok(pdf);
    }
    public static ComprobanteVentaDto ConstruirComprobante(
        Venta venta,
        IReadOnlyList<DetalleVenta> detalles) => new()
        {
            Venta = MapeoVentas.ADto(venta),
            NombreCliente = venta.NombreCliente,
            CiCliente = venta.CiCliente,
            NombreEmpleadoResponsable = venta.NombreEmpleadoResponsable,
            NombreEmpleadoAnulacion = venta.NombreEmpleadoAnulacion,
            Lineas = detalles.Select(MapeoVentas.ALineaDto).ToList()
        };
}

/// <summary>Traducciones entre entidades de venta y DTOs del frontend.</summary>
public static class MapeoVentas
{
    public static VentaDto ADto(Venta venta) => new()
    {
        IdVenta = venta.IdVenta,
        CodigoVenta = venta.CodigoVenta,
        EstadoVenta = venta.EstadoVenta,
        IdCliente = venta.IdCliente,
        MetodoPago = venta.MetodoPago,
        EstadoPago = venta.EstadoPago,
        MontoSubtotal = venta.MontoSubtotal,
        MontoDescuento = venta.MontoDescuento,
        DescuentoDetalle = venta.DescuentoDetalle,
        MontoTotal = venta.MontoTotal,
        FechaRegistro = venta.FechaRegistro,
        FechaAnulacion = venta.FechaAnulacion,
        MotivoAnulacion = venta.MotivoAnulacion
    };

    public static LineaVentaDto ALineaDto(DetalleVenta detalle) => new()
    {
        Nombre = detalle.NombreProducto,
        Codigo = detalle.CodigoProducto,
        Unidad = detalle.UnidadMedida,
        Cantidad = detalle.Cantidad,
        Precio = detalle.PrecioUnitario,
        Total = detalle.TotalProducto
    };
}
