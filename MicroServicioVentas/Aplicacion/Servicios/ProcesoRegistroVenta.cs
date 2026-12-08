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
/// Caso de uso del proceso de registro de venta. Valida la solicitud con datos
/// reales de Clientes y Productos, calcula los descuentos con Strategy y
/// coordina la saga: persiste la venta, la clave de idempotencia y el comando
/// de stock en la misma transacción local (Outbox) y espera el desenlace.
/// </summary>
public sealed class ProcesoRegistroVenta : IProcesoRegistroVenta
{
    private const string TipoIdempotencia = EventosSaga.VentaRegistrar;
    private static readonly TimeSpan LimiteSaga = TimeSpan.FromSeconds(35);

    private readonly IClientesConsulta _clientes;
    private readonly IProductosConsulta _productos;
    private readonly ICalculadoraVenta _calculadora;
    private readonly IGestorActualizacionStock _actualizacion;
    private readonly CreadorRepositorio<IRepositorioVenta> _creadorVentas;
    private readonly CreadorRepositorio<IRepositorioSaga> _creadorSagas;
    private readonly CreadorRepositorio<IRepositorioIdempotencia> _creadorIdempotencia;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IEsperaSagas _esperas;
    private readonly ILogger<ProcesoRegistroVenta> _logger;

    public ProcesoRegistroVenta(
        IClientesConsulta clientes,
        IProductosConsulta productos,
        ICalculadoraVenta calculadora,
        IGestorActualizacionStock actualizacion,
        CreadorRepositorio<IRepositorioVenta> creadorVentas,
        CreadorRepositorio<IRepositorioSaga> creadorSagas,
        CreadorRepositorio<IRepositorioIdempotencia> creadorIdempotencia,
        IUnidadDeTrabajo unidad,
        IEsperaSagas esperas,
        ILogger<ProcesoRegistroVenta> logger)
    {
        _clientes = clientes;
        _productos = productos;
        _calculadora = calculadora;
        _actualizacion = actualizacion;
        _creadorVentas = creadorVentas;
        _creadorSagas = creadorSagas;
        _creadorIdempotencia = creadorIdempotencia;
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

        string claveIdempotencia =
            IdempotenciaVentas.NormalizarClave(solicitud.ClaveIdempotencia);

        // Validación temprana: un reintento de red o un doble clic con la misma
        // clave devuelve el resultado ya persistido sin volver a ejecutar nada.
        IRepositorioIdempotencia idempotenciaPrevia =
            _creadorIdempotencia.CrearRepositorio();
        RegistroIdempotencia? previo =
            await idempotenciaPrevia.ObtenerAsync(claveIdempotencia, ct);

        if (previo is not null)
        {
            ResultadoVentaDto? cacheado =
                IdempotenciaVentas.LeerRespuesta(previo);

            if (IdempotenciaVentas.EstaCompletada(previo)
                && cacheado is not null)
            {
                return cacheado;
            }

            if (IdempotenciaVentas.DebeBloquear(previo))
            {
                return Fallo(
                    "La venta ya está siendo procesada. Espere unos segundos " +
                    "y consulte el historial antes de reintentar.");
            }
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
            IRepositorioIdempotencia idempotencia =
                _creadorIdempotencia.CrearRepositorio();

            // La reserva de la clave ocurre dentro de la misma transacción que
            // la venta: si algo falla, no queda una operación marcada como
            // procesada sin su efecto persistido. ReclamarAsync también admite
            // reintentos legítimos de un intento anterior fallido.
            bool reservada = await idempotencia.ReclamarAsync(
                claveIdempotencia,
                TipoIdempotencia,
                IdempotenciaVentas.VigenciaEnProceso,
                ct);

            if (!reservada)
            {
                RegistroIdempotencia? concurrente =
                    await idempotencia.ObtenerAsync(claveIdempotencia, ct);

                await _unidad.RevertirAsync();
                _esperas.Olvidar(correlationId);

                ResultadoVentaDto? cacheado = concurrente is null
                    ? null
                    : IdempotenciaVentas.LeerRespuesta(concurrente);

                if (IdempotenciaVentas.EstaCompletada(concurrente)
                    && cacheado is not null)
                {
                    return cacheado;
                }

                return Fallo(
                    "La venta ya está siendo procesada. Espere unos segundos " +
                    "y consulte el historial antes de reintentar.");
            }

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
            await GuardarResultadoAsync(
                claveIdempotencia,
                EstadosIdempotencia.Pendiente,
                null);

            _logger.LogWarning(
                "La saga de registro {CorrelationId} no respondió a tiempo.",
                correlationId);

            return Fallo(
                "La saga de registro no respondió a tiempo. La operación quedó " +
                "pendiente y será recuperada automáticamente.");
        }

        await GuardarResultadoAsync(
            claveIdempotencia,
            resultado.Exito
                ? EstadosIdempotencia.Completado
                : EstadosIdempotencia.Fallido,
            resultado);

        return resultado;
    }

    // ===================== Idempotencia =====================

    private async Task GuardarResultadoAsync(
        string clave,
        string estado,
        ResultadoVentaDto? resultado)
    {
        try
        {
            IRepositorioIdempotencia idempotencia =
                _creadorIdempotencia.CrearRepositorio();

            await idempotencia.ActualizarResultadoAsync(
                clave,
                estado,
                IdempotenciaVentas.Serializar(resultado),
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            // La venta ya quedó persistida; un fallo al guardar la respuesta
            // idempotente no debe romper la respuesta al usuario.
            _logger.LogError(
                ex,
                "No se pudo persistir el resultado idempotente {Clave}",
                clave);
        }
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
