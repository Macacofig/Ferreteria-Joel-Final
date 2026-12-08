using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Dominio.Resultados;
using MicroServicioVentas.Infraestructura.Fabricas;
using MicroServicioVentas.Aplicacion.Utilidades;
using Microsoft.Extensions.Logging;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Fachada (Facade) del proceso de registro de venta. Valida la solicitud con
/// datos reales de Clientes y Productos, calcula los descuentos con Strategy y
/// coordina la saga: persiste la venta y el comando de stock en la misma
/// transacción local (Outbox) y espera el desenlace de la saga orquestada.
/// </summary>
public sealed class FachadaVenta : IFachadaVenta
{
    private static readonly TimeSpan LimiteSaga = TimeSpan.FromSeconds(35);

    private readonly IClientesConsulta _clientes;
    private readonly IProductosConsulta _productos;
    private readonly ICalculadoraVenta _calculadora;
    private readonly IFachadaActualizacion _actualizacion;
    private readonly CreadorRepositorio<IRepositorioVenta> _creadorVentas;
    private readonly CreadorRepositorio<IRepositorioSaga> _creadorSagas;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IEsperaSagas _esperas;
    private readonly ILogger<FachadaVenta> _logger;

    public FachadaVenta(
        IClientesConsulta clientes,
        IProductosConsulta productos,
        ICalculadoraVenta calculadora,
        IFachadaActualizacion actualizacion,
        CreadorRepositorio<IRepositorioVenta> creadorVentas,
        CreadorRepositorio<IRepositorioSaga> creadorSagas,
        IUnidadDeTrabajo unidad,
        IEsperaSagas esperas,
        ILogger<FachadaVenta> logger)
    {
        _clientes = clientes;
        _productos = productos;
        _calculadora = calculadora;
        _actualizacion = actualizacion;
        _creadorVentas = creadorVentas;
        _creadorSagas = creadorSagas;
        _unidad = unidad;
        _esperas = esperas;
        _logger = logger;
    }

    public async Task<CalculoVentaDto> CalcularAsync(
        SolicitudVenta solicitud,
        string? token,
        CancellationToken ct = default)
    {
        Result<PreparacionVenta> preparacion =
            await PrepararAsync(solicitud, token, ct);

        if (preparacion.EsFallo)
        {
            return new CalculoVentaDto
            {
                Exito = false,
                Mensaje = preparacion.Error,
                Errores = preparacion.ErroresCampo.ToDictionary(
                    e => e.Key,
                    e => e.Value)
            };
        }

        CalculoVenta calculo = preparacion.Valor!.Calculo;

        return new CalculoVentaDto
        {
            Exito = true,
            Mensaje = calculo.Descuento > 0
                ? "Descuentos calculados correctamente."
                : "La venta no alcanza ninguna promoción.",
            Subtotal = calculo.Subtotal,
            Descuento = calculo.Descuento,
            Total = calculo.Total,
            DescuentoDetalle = calculo.DescuentoDetalle,
            Detalles = calculo.Lineas.Select(ALineaDto).ToList()
        };
    }

    public async Task<ResultadoVentaDto> RegistrarAsync(
        SolicitudVenta solicitud,
        int idEmpleado,
        string nombreEmpleado,
        string? token,
        CancellationToken ct = default)
    {
        if (idEmpleado <= 0)
        {
            return Fallo(
                "No se pudo identificar al empleado autenticado.",
                new Dictionary<string, string>
                {
                    ["empleado"] = "El token no contiene id_empleado."
                });
        }

        Result<PreparacionVenta> preparacion =
            await PrepararAsync(solicitud, token, ct);

        if (preparacion.EsFallo)
        {
            return Fallo(
                preparacion.Error,
                preparacion.ErroresCampo.ToDictionary(
                    e => e.Key,
                    e => e.Value));
        }

        PreparacionVenta datos = preparacion.Valor!;
        string correlationId = Guid.NewGuid().ToString("N");
        DateTime ahora = FechaBolivia.Ahora();

        Venta venta = new()
        {
            EstadoVenta = EstadosVenta.Registrada,
            IdCliente = datos.Cliente.IdCliente,
            NombreCliente = datos.Cliente.NombreCompleto,
            CiCliente = datos.Cliente.CiCompleta,
            MetodoPago = datos.MetodoPago,
            EstadoPago = MetodosPago.Pagado,
            MontoSubtotal = datos.Calculo.Subtotal,
            MontoDescuento = datos.Calculo.Descuento,
            DescuentoDetalle = datos.Calculo.DescuentoDetalle,
            MontoTotal = datos.Calculo.Total,
            FechaRegistro = ahora,
            FechaActualizacion = ahora,
            UsuarioCreacion = idEmpleado,
            NombreEmpleadoResponsable = nombreEmpleado,
            OutboxEstado = EstadosOutboxVenta.Pendiente
        };

        List<DetalleVenta> detalles = datos.Calculo.Lineas
            .Select(l => new DetalleVenta
            {
                IdProducto = l.IdProducto,
                NombreProducto = l.Nombre,
                CodigoProducto = l.Codigo,
                UnidadMedida = l.Unidad,
                Cantidad = l.Cantidad,
                PrecioUnitario = l.Precio,
                TotalProducto = l.Total,
                FechaRegistro = ahora,
                IdEmpleadoResponsable = idEmpleado
            })
            .ToList();

        _esperas.Registrar(correlationId);

        try
        {
            await _unidad.IniciarAsync(ct);

            IRepositorioVenta ventas = _creadorVentas.CrearRepositorio();
            IRepositorioSaga sagas = _creadorSagas.CrearRepositorio();

            int idVenta = await ventas.InsertarAsync(venta, detalles, ct);
            venta.IdVenta = idVenta;

            string codigo = $"VEN-{idVenta:D6}";
            await ventas.AsignarCodigoAsync(idVenta, codigo, ct);
            venta.CodigoVenta = codigo;

            await sagas.InsertarAsync(new SagaState
            {
                CorrelationId = correlationId,
                Tipo = TiposSaga.RegistroVenta,
                Estado = EstadosSaga.Pendiente,
                PasoActual = PasosSaga.DescontarStock,
                IdVenta = idVenta,
                Payload = JsonSerializer.Serialize(datos.LineasStock),
                FechaCreacion = ahora,
                FechaActualizacion = ahora
            }, ct);

            Result encolado = await _actualizacion.SolicitarDescuentoAsync(
                idVenta,
                datos.LineasStock,
                correlationId,
                ct);

            if (encolado.EsFallo)
            {
                await _unidad.RevertirAsync();
                _esperas.Olvidar(correlationId);
                return Fallo(encolado.Error);
            }

            await _unidad.ConfirmarAsync(ct);
        }
        catch (Exception ex)
        {
            await _unidad.RevertirAsync();
            _esperas.Olvidar(correlationId);
            _logger.LogError(ex, "No se pudo iniciar la saga de registro de venta");
            return Fallo(
                "No se pudo iniciar el registro de la venta. Inténtelo nuevamente.");
        }

        ResultadoVentaDto? resultado =
            await _esperas.EsperarAsync(correlationId, LimiteSaga, ct);

        if (resultado is null)
        {
            _logger.LogWarning(
                "La saga de registro {CorrelationId} no respondió a tiempo.",
                correlationId);

            return Fallo(
                "La saga de registro no respondió a tiempo. La operación quedó " +
                "pendiente y será recuperada automáticamente.");
        }

        return resultado;
    }

    // ===================== Preparación y validaciones =====================

    private async Task<Result<PreparacionVenta>> PrepararAsync(
        SolicitudVenta solicitud,
        string? token,
        CancellationToken ct)
    {
        if (solicitud is null)
        {
            return Result.Fallo<PreparacionVenta>(
                "Los datos de la venta son obligatorios.");
        }

        if (solicitud.IdCliente <= 0)
        {
            return Result.Fallo<PreparacionVenta>(
                "Debe seleccionar un cliente.",
                erroresCampo: new Dictionary<string, string>
                {
                    ["idCliente"] = "El cliente es obligatorio."
                });
        }

        string metodo = (solicitud.MetodoPago ?? string.Empty).Trim();
        string? metodoValido = MetodosPago.Permitidos
            .FirstOrDefault(m => string.Equals(
                m, metodo, StringComparison.OrdinalIgnoreCase));

        if (metodoValido is null)
        {
            return Result.Fallo<PreparacionVenta>(
                "El método de pago no es válido.",
                erroresCampo: new Dictionary<string, string>
                {
                    ["metodoPago"] = "Seleccione Efectivo, Tarjeta, Transferencia o QR."
                });
        }

        if (solicitud.Lineas is null || solicitud.Lineas.Count == 0)
        {
            return Result.Fallo<PreparacionVenta>(
                "Debe agregar al menos un producto a la venta.",
                erroresCampo: new Dictionary<string, string>
                {
                    ["lineas"] = "La venta no tiene productos."
                });
        }

        Dictionary<int, int> cantidades = new();

        foreach (SolicitudLinea linea in solicitud.Lineas)
        {
            if (linea.IdProducto <= 0)
            {
                return Result.Fallo<PreparacionVenta>(
                    "Todas las líneas deben indicar un producto válido.");
            }

            if (linea.Cantidad <= 0)
            {
                return Result.Fallo<PreparacionVenta>(
                    "Todas las cantidades deben ser mayores a cero.");
            }

            if (linea.Cantidad > 99_999)
            {
                return Result.Fallo<PreparacionVenta>(
                    "La cantidad solicitada es demasiado grande.");
            }

            cantidades[linea.IdProducto] =
                cantidades.GetValueOrDefault(linea.IdProducto) + linea.Cantidad;
        }

        Result<ClienteConsulta> clienteResultado =
            await _clientes.ObtenerAsync(solicitud.IdCliente, token, ct);

        if (clienteResultado.EsFallo)
        {
            return Result.Fallo<PreparacionVenta>(
                clienteResultado.Error,
                clienteResultado.TipoError);
        }

        ClienteConsulta cliente = clienteResultado.Valor!;

        if (!cliente.Activo)
        {
            return Result.Fallo<PreparacionVenta>(
                "El cliente seleccionado está dado de baja.",
                TipoError.Conflicto);
        }

        List<LineaCalculada> lineas = new();
        List<LineaStock> lineasStock = new();
        Dictionary<string, string> errores = new();

        foreach ((int idProducto, int cantidad) in cantidades)
        {
            Result<ProductoConsulta> productoResultado =
                await _productos.ObtenerAsync(idProducto, token, ct);

            if (productoResultado.EsFallo)
            {
                errores[$"producto_{idProducto}"] = productoResultado.Error;
                continue;
            }

            ProductoConsulta producto = productoResultado.Valor!;

            if (producto.Estado != 1)
            {
                errores[$"producto_{idProducto}"] =
                    $"El producto {producto.Nombre} no está activo.";
                continue;
            }

            if (producto.PrecioVenta <= 0m)
            {
                errores[$"producto_{idProducto}"] =
                    $"El producto {producto.Nombre} no tiene precio de venta.";
                continue;
            }

            if (producto.CantidadStock < cantidad)
            {
                errores[$"producto_{idProducto}"] =
                    $"Stock insuficiente de {producto.Nombre}: " +
                    $"disponible {producto.CantidadStock}, solicitado {cantidad}.";
                continue;
            }

            lineas.Add(new LineaCalculada
            {
                IdProducto = producto.IdProducto,
                Nombre = producto.Nombre,
                Codigo = producto.Codigo,
                Unidad = producto.UnidadMedida,
                Marca = producto.Marca ?? string.Empty,
                Categoria = producto.Categoria ?? string.Empty,
                Cantidad = cantidad,
                Precio = producto.PrecioVenta,
                Total = Math.Round(producto.PrecioVenta * cantidad, 2),
                StockDisponible = producto.CantidadStock
            });

            lineasStock.Add(new LineaStock
            {
                IdProducto = producto.IdProducto,
                Cantidad = cantidad
            });
        }

        if (errores.Count > 0)
        {
            return Result.Fallo<PreparacionVenta>(
                string.Join(" ", errores.Values),
                TipoError.Validacion,
                errores);
        }

        CalculoVenta calculo = _calculadora.Calcular(lineas);

        return Result.Ok(new PreparacionVenta(
            cliente,
            metodoValido,
            calculo,
            lineasStock));
    }

    private static LineaVentaDto ALineaDto(LineaCalculada linea) => new()
    {
        Nombre = linea.Nombre,
        Codigo = linea.Codigo,
        Unidad = linea.Unidad,
        Cantidad = linea.Cantidad,
        Precio = linea.Precio,
        Total = linea.Total
    };

    private static ResultadoVentaDto Fallo(
        string mensaje,
        IReadOnlyDictionary<string, string>? errores = null) =>
        new()
        {
            Exito = false,
            Mensaje = mensaje,
            Errores = errores?.ToDictionary(e => e.Key, e => e.Value)
                ?? new Dictionary<string, string>()
        };

    private sealed record PreparacionVenta(
        ClienteConsulta Cliente,
        string MetodoPago,
        CalculoVenta Calculo,
        List<LineaStock> LineasStock);
}
