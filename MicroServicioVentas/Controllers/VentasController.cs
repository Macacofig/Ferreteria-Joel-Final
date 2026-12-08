using System.Security.Claims;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Resultados;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroServicioVentas.Controllers;

/// <summary>
/// Adaptador de entrada HTTP del microservicio de ventas. Todas las rutas
/// están bajo <c>/api/</c> para coincidir con lo que espera el frontend
/// (<see cref="VentasApiCliente"/>). Las respuestas son los DTOs directos
/// (sin envoltorio <c>RespuestaApi&lt;T&gt;</c>) y los errores incluyen
/// la propiedad <c>mensaje</c>.
/// </summary>
[ApiController]
[Route("api")]
[Authorize(Roles = RolesSistema.AdministradorOEmpleado)]
public sealed class VentasController : ControllerBase
{
    private readonly IServicioIntegracion _integracion;
    private readonly IProcesoRegistroVenta _procesoRegistro;
    private readonly IProcesoAnulacionVenta _procesoAnulacion;
    private readonly IServicioVentas _servicioVentas;

    public VentasController(
        IServicioIntegracion integracion,
        IProcesoRegistroVenta procesoRegistro,
        IProcesoAnulacionVenta procesoAnulacion,
        IServicioVentas servicioVentas)
    {
        _integracion = integracion;
        _procesoRegistro = procesoRegistro;
        _procesoAnulacion = procesoAnulacion;
        _servicioVentas = servicioVentas;
    }

    // ===================== Clientes (proxy) =====================

    /// <summary>Busca clientes activos por término (nombre, CI, etc.).</summary>
    /// <response code="200">{clientes:[{id,ci,nombre}]}</response>
    [HttpGet("clientes/buscar")]
    public async Task<IActionResult> BuscarClientes(
        [FromQuery] string termino = "",
        CancellationToken ct = default)
    {
        string token = ObtenerToken();

        Result<IReadOnlyList<ClienteConsulta>> resultado =
            await _integracion.BuscarClientesAsync(termino, token, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        var clientes = (resultado.Valor ?? new List<ClienteConsulta>())
            .Select(c => new
            {
                id = c.IdCliente,
                ci = c.CiCompleta,
                nombre = c.NombreCompleto
            })
            .ToList();

        return Ok(new { clientes });
    }

    /// <summary>Crea un cliente nuevo y lo devuelve en el formato del front.</summary>
    /// <response code="200">ResultadoVentaApi directo</response>
    [HttpPost("clientes/crear")]
    public async Task<IActionResult> CrearCliente(
        [FromBody] CrearClienteRequest solicitud,
        CancellationToken ct = default)
    {
        if (solicitud is null)
        {
            return BadRequest(new { mensaje = "Los datos del cliente son obligatorios." });
        }

        string token = ObtenerToken();

        Result<ClienteConsulta> resultado =
            await _integracion.CrearClienteAsync(new DatosClienteNuevo
            {
                Ci = solicitud.Ci,
                Extension = solicitud.Extension,
                Nombre = solicitud.Nombre,
                Apellido = solicitud.Apellido
            }, token, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        ClienteConsulta cliente = resultado.Valor!;

        return Ok(new
        {
            exito = true,
            mensaje = "Cliente creado correctamente.",
            id = cliente.IdCliente,
            ci = cliente.CiCompleta,
            nombre = cliente.NombreCompleto,
            idVenta = 0,
            codigoVenta = (string?)null,
            montoTotal = 0m,
            detalles = Array.Empty<object>(),
            errores = new Dictionary<string, string>()
        });
    }

    // ===================== Productos (proxy) =====================

    /// <summary>Busca productos por término para la venta.</summary>
    /// <response code="200">{productos:[{id,codigo,nombre,unidad,precio,stock}]}</response>
    [HttpGet("productos/buscar")]
    public async Task<IActionResult> BuscarProductos(
        [FromQuery] string termino = "",
        CancellationToken ct = default)
    {
        string token = ObtenerToken();

        Result<IReadOnlyList<ProductoConsulta>> resultado =
            await _integracion.BuscarProductosAsync(termino, token, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        var productos = (resultado.Valor ?? new List<ProductoConsulta>())
            .Select(p => new
            {
                id = p.IdProducto,
                codigo = p.Codigo,
                nombre = p.Nombre,
                unidad = p.UnidadMedida,
                precio = p.PrecioVenta,
                stock = p.CantidadStock
            })
            .ToList();

        return Ok(new { productos });
    }

    /// <summary>Catálogo completo de productos (para la vista de selección).</summary>
    /// <response code="200">{productos:[ProductoCatalogoApi]}</response>
    [HttpGet("productos/catalogo")]
    public async Task<IActionResult> CatalogoProductos(
        [FromQuery] bool soloActivos = false,
        CancellationToken ct = default)
    {
        string token = ObtenerToken();

        Result<IReadOnlyList<ProductoConsulta>> resultado =
            await _integracion.CatalogoProductosAsync(soloActivos, token, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        var productos = (resultado.Valor ?? new List<ProductoConsulta>())
            .Select(p => new
            {
                id = p.IdProducto,
                codigo = p.Codigo,
                nombre = p.Nombre,
                descripcion = p.Descripcion,
                marca = p.Marca ?? string.Empty,
                categoria = p.Categoria ?? string.Empty,
                unidad = p.UnidadMedida,
                precio = p.PrecioVenta,
                stock = p.CantidadStock,
                estado = p.Estado,
                activo = p.Estado == 1
            })
            .ToList();

        return Ok(new { productos });
    }

    // ===================== Ventas =====================

    /// <summary>Consulta agregada para Reportes, sin una petición por cada venta.</summary>
    [HttpGet("ventas/por-producto")]
    public async Task<IActionResult> PorProducto(
        [FromQuery] int cantidadMinima = 3,
        [FromQuery] string metodoPago = "Efectivo",
        CancellationToken ct = default)
    {
        var resultado = await _servicioVentas.ResumirPorProductoAsync(cantidadMinima, metodoPago, ct);
        return resultado.EsFallo
            ? BadRequest(new { mensaje = resultado.Error })
            : Ok(new { filas = resultado.Valor });
    }

    /// <summary>Previsualiza el cálculo (subtotal, descuentos, total).</summary>
    /// <response code="200">CalculoVentaDto</response>
    [HttpPost("ventas/calcular")]
    public async Task<IActionResult> Calcular(
        [FromBody] SolicitudVenta solicitud,
        CancellationToken ct = default)
    {
        string token = ObtenerToken();

        CalculoVentaDto calculo = await _procesoRegistro.CalcularAsync(solicitud, token, ct);

        return Ok(calculo);
    }

    /// <summary>Registra una venta (inicia la saga orquestada).</summary>
    /// <response code="200">ResultadoVentaApi directo</response>
    [HttpPost("ventas/registrar")]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarVentaRequest solicitud,
        CancellationToken ct = default)
    {
        if (solicitud is null)
        {
            return BadRequest(new { mensaje = "Los datos de la venta son obligatorios." });
        }

        int? idEmpleado = ObtenerIdEmpleado();
        string nombreEmpleado = ObtenerNombreEmpleado();

        if (idEmpleado is null or <= 0)
        {
            return BadRequest(new
            {
                mensaje = "No se pudo identificar al empleado autenticado.",
                errores = new Dictionary<string, string>
                {
                    ["empleado"] = "El token no contiene id_empleado."
                }
            });
        }

        SolicitudVenta venta = new()
        {
            IdCliente = solicitud.IdCliente,
            MetodoPago = solicitud.MetodoPago,
            EstadoPago = solicitud.EstadoPago,
            ClaveIdempotencia = solicitud.ClaveIdempotencia,
            Lineas = solicitud.Lineas.Select(l => new SolicitudLinea
            {
                IdProducto = l.IdProducto,
                Cantidad = l.Cantidad
            }).ToList()
        };

        ResultadoVentaDto resultado =
            await _procesoRegistro.RegistrarAsync(
                venta,
                idEmpleado.Value,
                nombreEmpleado,
                ObtenerToken(),
                ct);

        return Ok(new
        {
            exito = resultado.Exito,
            mensaje = resultado.Mensaje,
            id = resultado.Id,
            ci = resultado.Ci,
            nombre = resultado.Nombre,
            idVenta = resultado.IdVenta,
            codigoVenta = resultado.CodigoVenta,
            montoSubtotal = resultado.MontoSubtotal,
            montoDescuento = resultado.MontoDescuento,
            descuentoDetalle = resultado.DescuentoDetalle,
            montoTotal = resultado.MontoTotal,
            detalles = resultado.Detalles,
            errores = resultado.Errores
        });
    }

    /// <summary>Historial de ventas para la tabla del frontend.</summary>
    /// <response code="200">{ventas:[{venta,nombreCliente}]}</response>
    [HttpGet("ventas/historial")]
    public async Task<IActionResult> Historial(CancellationToken ct = default)
    {
        Result<IReadOnlyList<VentaListadoDto>> resultado =
            await _servicioVentas.ListarAsync(ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        var ventas = (resultado.Valor ?? new List<VentaListadoDto>())
            .Select(v => new
            {
                venta = new
                {
                    idVenta = v.Venta.IdVenta,
                    codigoVenta = v.Venta.CodigoVenta,
                    estadoVenta = v.Venta.EstadoVenta,
                    metodoPago = v.Venta.MetodoPago,
                    estadoPago = v.Venta.EstadoPago,
                    montoSubtotal = v.Venta.MontoSubtotal,
                    montoDescuento = v.Venta.MontoDescuento,
                    descuentoDetalle = v.Venta.DescuentoDetalle,
                    montoTotal = v.Venta.MontoTotal,
                    fechaRegistro = v.Venta.FechaRegistro,
                    fechaAnulacion = v.Venta.FechaAnulacion,
                    motivoAnulacion = v.Venta.MotivoAnulacion
                },
                nombreCliente = v.NombreCliente
            })
            .ToList();

        return Ok(new { ventas });
    }

    /// <summary>Detalle completo de una venta (modal solo lectura).</summary>
    /// <response code="200">DetalleVentaApi directo</response>
    [HttpGet("ventas/detalle/{idVenta:int}")]
    public async Task<IActionResult> Detalle(
        int idVenta,
        CancellationToken ct = default)
    {
        Result<DetalleVentaDto> resultado =
            await _servicioVentas.ObtenerDetalleAsync(idVenta, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        DetalleVentaDto d = resultado.Valor!;

        return Ok(new
        {
            codigoVenta = d.CodigoVenta,
            estadoVenta = d.EstadoVenta,
            metodoPago = d.MetodoPago,
            estadoPago = d.EstadoPago,
            fecha = d.Fecha,
            montoSubtotal = d.MontoSubtotal,
            montoDescuento = d.MontoDescuento,
            descuentoDetalle = d.DescuentoDetalle,
            total = d.Total,
            motivoAnulacion = d.MotivoAnulacion,
            nombreCliente = d.NombreCliente,
            ciCliente = d.CiCliente,
            nombreEmpleadoResponsable = d.NombreEmpleadoResponsable,
            nombreEmpleadoAnulacion = d.NombreEmpleadoAnulacion,
            lineas = d.Lineas
        });
    }

    /// <summary>Anula una venta (saga de compensación de stock).</summary>
    /// <response code="200">ResultadoVentaApi directo</response>
    [HttpPost("ventas/anular")]
    public async Task<IActionResult> Anular(
        [FromBody] SolicitudAnulacion solicitud,
        CancellationToken ct = default)
    {
        if (solicitud is null)
        {
            return BadRequest(new { mensaje = "Los datos de la anulación son obligatorios." });
        }

        int? idEmpleado = ObtenerIdEmpleado();
        string nombreEmpleado = ObtenerNombreEmpleado();

        if (idEmpleado is null or <= 0)
        {
            return BadRequest(new
            {
                mensaje = "No se pudo identificar al empleado que anula la venta."
            });
        }

        ResultadoVentaDto resultado =
            await _procesoAnulacion.AnularAsync(
                solicitud.IdVenta,
                solicitud.Motivo,
                idEmpleado.Value,
                nombreEmpleado,
                solicitud.ClaveIdempotencia,
                ObtenerToken(),
                ct);

        return Ok(new
        {
            exito = resultado.Exito,
            mensaje = resultado.Mensaje,
            idVenta = resultado.IdVenta
        });
    }

    // ===================== Comprobante =====================

    /// <summary>Datos del comprobante (JSON) para la vista previa.</summary>
    /// <response code="200">{comprobante:ComprobanteVentaApi}</response>
    [HttpGet("ventas/comprobante/{idVenta:int}")]
    public async Task<IActionResult> Comprobante(
        int idVenta,
        CancellationToken ct = default)
    {
        string token = ObtenerToken();

        Result<ComprobanteVentaDto> resultado =
            await _servicioVentas.ObtenerComprobanteAsync(idVenta, token, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        ComprobanteVentaDto c = resultado.Valor!;

        return Ok(new
        {
            exito = true,
            comprobante = new
            {
                venta = new
                {
                    idVenta = c.Venta.IdVenta,
                    codigoVenta = c.Venta.CodigoVenta,
                    estadoVenta = c.Venta.EstadoVenta,
                    metodoPago = c.Venta.MetodoPago,
                    estadoPago = c.Venta.EstadoPago,
                    montoSubtotal = c.Venta.MontoSubtotal,
                    montoDescuento = c.Venta.MontoDescuento,
                    descuentoDetalle = c.Venta.DescuentoDetalle,
                    montoTotal = c.Venta.MontoTotal,
                    fechaRegistro = c.Venta.FechaRegistro,
                    fechaAnulacion = c.Venta.FechaAnulacion,
                    motivoAnulacion = c.Venta.MotivoAnulacion
                },
                nombreCliente = c.NombreCliente,
                ciCliente = c.CiCliente,
                nombreEmpleadoResponsable = c.NombreEmpleadoResponsable,
                nombreEmpleadoAnulacion = c.NombreEmpleadoAnulacion,
                lineas = c.Lineas
            }
        });
    }

    /// <summary>PDF del comprobante (bytes).</summary>
    /// <response code="200">application/pdf</response>
    [HttpGet("ventas/comprobante/{idVenta:int}/pdf")]
    public async Task<IActionResult> ComprobantePdf(
        int idVenta,
        CancellationToken ct = default)
    {
        string token = ObtenerToken();

        Result<byte[]> resultado =
            await _servicioVentas.ObtenerComprobantePdfAsync(idVenta, token, ct);

        if (resultado.EsFallo)
        {
            return ResponderError(resultado.Error, resultado.TipoError);
        }

        Response.Headers.Append(
            "Content-Disposition",
            $"inline; filename=\"comprobante-{idVenta}.pdf\"");

        return File(resultado.Valor!, "application/pdf");
    }

    // ===================== Helpers =====================

    private string ObtenerToken() =>
        Request.Headers.Authorization.FirstOrDefault()?.Replace("Bearer ", "") ?? string.Empty;

    private int? ObtenerIdEmpleado()
    {
        string? valor = User.FindFirstValue("id_empleado");
        return int.TryParse(valor, out int id) ? id : null;
    }

    private string ObtenerNombreEmpleado() =>
        User.FindFirstValue(ClaimTypes.Name)
        ?? User.Identity?.Name
        ?? User.FindFirstValue("preferred_username")
        ?? string.Empty;

    private IActionResult ResponderError(string mensaje, TipoError tipo)
    {
        object cuerpo = new { mensaje };

        return tipo switch
        {
            TipoError.NoEncontrado => NotFound(cuerpo),
            TipoError.Conflicto => Conflict(cuerpo),
            _ => BadRequest(cuerpo)
        };
    }

    // ===================== DTOs de entrada del frontend =====================

    public sealed class CrearClienteRequest
    {
        public int? Ci { get; set; }
        public string? Extension { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
    }

    public sealed class RegistrarVentaRequest
    {
        public int IdCliente { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public string EstadoPago { get; set; } = string.Empty;
        public string? ClaveIdempotencia { get; set; }
        public List<LineaVentaRequest> Lineas { get; set; } = new();
    }

    public sealed class LineaVentaRequest
    {
        public int IdProducto { get; set; }
        public int Cantidad { get; set; }
    }
}
