using FERRETERIA__Joel.Dominio.Constantes;
using FERRETERIA__Joel.Ayudantes;
using FERRETERIA__Joel.Fachadas;
using FERRETERIA__Joel.Modelos;
using FERRETERIA__Joel.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FERRETERIA__Joel.Pages
{
    /// <summary>
    /// Pantalla de registro de venta. La presentación solo habla con la
    /// <see cref="IFachadaVenta"/>, que delega en el Adapter HTTP: nunca accede
    /// a repositorios ni transacciones. El precio y los totales siempre se
    /// resuelven en la API, enviando únicamente producto y cantidad.
    /// </summary>
    [Authorize(Roles = RolesSistema.EmpleadoVenta)]
    public class VentaModel : PageModel
    {
        private readonly IFachadaVenta _fachadaVenta;
        private readonly AuditoriaApi _auditoria;
        private readonly ILogger<VentaModel> _logger;

        public VentaModel(
            IFachadaVenta fachadaVenta,
            AuditoriaApi auditoria,
            ILogger<VentaModel> logger)
        {
            _fachadaVenta = fachadaVenta;
            _auditoria = auditoria;
            _logger = logger;
        }

        public void OnGet()
        {
            // Una clave por carga de formulario: los reintentos o el doble clic
            // reutilizan la misma y el backend devuelve el resultado ya emitido.
            ClaveIdempotencia ??= Guid.NewGuid().ToString("N");
        }

        public IReadOnlyList<string> MetodosPago { get; } = new[]
        {
            "Efectivo", "Tarjeta", "Transferencia", "QR"
        };

        [BindProperty]
        public int IdCliente { get; set; }

        [BindProperty]
        public string? NombreCliente { get; set; }

        [BindProperty]
        public string MetodoPago { get; set; } = "Efectivo";

        [BindProperty]
        public List<LineaVentaSolicitada> Lineas { get; set; } = new();

        [BindProperty]
        public string? ClaveIdempotencia { get; set; }

        public string? MensajeError { get; set; }

        public async Task<IActionResult> OnGetBuscarClientesAsync(string? termino)
        {
            try
            {
                var clientes = (await _fachadaVenta.BuscarClientesAsync(
                        termino ?? string.Empty))
                    .Select(c => new
                    {
                        id = c.Id,
                        ci = c.Ci,
                        nombre = c.Nombre
                    });

                return new JsonResult(clientes);
            }
            catch (VentasApiException ex)
            {
                _logger.LogWarning(ex, "Error al buscar clientes desde Ventas");
                return StatusCode(ex.Estado, new { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al buscar clientes desde Ventas");
                return StatusCode(503, new
                {
                    mensaje = "No se pudieron buscar clientes. Revise la conexión con el servicio de ventas."
                });
            }
        }

        public async Task<IActionResult> OnGetBuscarProductosAsync(string? termino)
        {
            try
            {
                var productos = (await _fachadaVenta.BuscarProductosAsync(
                        termino ?? string.Empty))
                    .Select(p => new
                    {
                        id = p.Id,
                        codigo = p.Codigo,
                        nombre = p.Nombre,
                        unidad = p.Unidad,
                        precio = p.Precio,
                        stock = p.Stock
                    });

                return new JsonResult(productos);
            }
            catch (VentasApiException ex)
            {
                _logger.LogWarning(ex, "Error al buscar productos desde Ventas");
                return StatusCode(ex.Estado, new { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al buscar productos desde Ventas");
                return StatusCode(503, new
                {
                    mensaje = "No se pudieron buscar productos. Revise la conexión con el servicio de ventas."
                });
            }
        }

        /// <summary>
        /// Previsualiza subtotal/descuentos/total usando las estrategias del servidor.
        /// </summary>
        public async Task<IActionResult> OnPostCalcularAsync()
        {
            try
            {
                CalculoVentaApi calculo = await _fachadaVenta.CalcularAsync(
                    ConstruirSolicitud());

                return new JsonResult(new
                {
                    exito = calculo.Exito,
                    mensaje = calculo.Mensaje,
                    subtotal = calculo.Subtotal,
                    descuento = calculo.Descuento,
                    total = calculo.Total,
                    descuentoDetalle = calculo.DescuentoDetalle
                });
            }
            catch (VentasApiException ex)
            {
                _logger.LogWarning(ex, "Error al calcular la venta");
                return StatusCode(ex.Estado, new { exito = false, mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al calcular la venta");
                return StatusCode(503, new
                {
                    exito = false,
                    mensaje = "No se pudo calcular el descuento. Revise la conexión con el servicio de ventas."
                });
            }
        }

        /// <summary>
        /// Registra un cliente desde el modal "Nuevo cliente" de la propia
        /// pantalla de venta. Al ser una llamada AJAX la página nunca se
        /// recarga y las líneas seleccionadas se conservan.
        /// </summary>
        public async Task<IActionResult> OnPostCrearClienteAsync(
            string? nuevoClienteCi,
            string? nuevoClienteExtension,
            string? nuevoClienteNombre,
            string? nuevoClienteApellido)
        {
            try
            {
                int? ci = int.TryParse(nuevoClienteCi?.Trim(), out int ciValor)
                    ? ciValor
                    : null;

                string? extension = string.IsNullOrWhiteSpace(nuevoClienteExtension)
                    ? null
                    : nuevoClienteExtension.Trim().ToUpperInvariant();

                ResultadoVentaApi resultado = await _fachadaVenta.CrearClienteAsync(
                    new CrearClienteApi
                    {
                        Ci = ci,
                        Extension = extension,
                        Nombre = nuevoClienteNombre,
                        Apellido = nuevoClienteApellido
                    });

                if (!resultado.Exito)
                {
                    await _auditoria.RegistrarAsync(
                        AuditoriaApi.Insertar,
                        AuditoriaApi.EntidadCliente,
                        null,
                        false);

                    return BadRequest(new
                    {
                        exito = false,
                        mensaje = resultado.Mensaje,
                        errores = resultado.Errores
                    });
                }

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadCliente,
                    resultado.Id,
                    true);

                return new JsonResult(new
                {
                    exito = true,
                    id = resultado.Id,
                    ci = resultado.Ci,
                    nombre = resultado.Nombre
                });
            }
            catch (VentasApiException ex)
            {
                _logger.LogWarning(ex, "Error al crear un cliente desde el modal de Ventas");

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadCliente,
                    null,
                    false);

                return StatusCode(ex.Estado, new
                {
                    exito = false,
                    mensaje = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear un cliente desde el modal de Ventas");

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadCliente,
                    null,
                    false);

                return StatusCode(503, new
                {
                    exito = false,
                    mensaje = "No se pudo guardar el cliente. Revise la conexión con el servicio de ventas."
                });
            }
        }

        public async Task<IActionResult> OnPostRegistrarAsync()
        {
            ResultadoVentaApi resultado;
            try
            {
                resultado = await _fachadaVenta.RegistrarAsync(
                    ConstruirSolicitud());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado al registrar la venta");
                MensajeError = "No se pudo registrar la venta. Revise la conexión con el servicio de ventas.";

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadVenta,
                    null,
                    false);

                return Page();
            }

            if (!resultado.Exito)
            {
                MensajeError = resultado.Mensaje;

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadVenta,
                    null,
                    false);

                return Page();
            }

            await _auditoria.RegistrarAsync(
                AuditoriaApi.Insertar,
                AuditoriaApi.EntidadVenta,
                resultado.IdVenta,
                true);

            TempData["Mensaje"] = resultado.Mensaje;
            return RedirectToPage("/Ventas");
        }

        public async Task<IActionResult> OnPostRegistrarAjaxAsync()
        {
            ResultadoVentaApi resultado;
            try
            {
                resultado = await _fachadaVenta.RegistrarAsync(
                    ConstruirSolicitud());
            }
            catch (VentasApiException ex)
            {
                _logger.LogWarning(ex, "Error al registrar la venta desde Ventas");

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadVenta,
                    null,
                    false);

                return StatusCode(ex.Estado, new
                {
                    exito = false,
                    mensaje = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado al registrar la venta");

                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadVenta,
                    null,
                    false);

                return StatusCode(503, new
                {
                    exito = false,
                    mensaje = "No se pudo registrar la venta. Revise la conexión con el servicio de ventas."
                });
            }

            if (!resultado.Exito)
            {
                await _auditoria.RegistrarAsync(
                    AuditoriaApi.Insertar,
                    AuditoriaApi.EntidadVenta,
                    null,
                    false);

                return BadRequest(new
                {
                    exito = false,
                    mensaje = resultado.Mensaje
                });
            }

            await _auditoria.RegistrarAsync(
                AuditoriaApi.Insertar,
                AuditoriaApi.EntidadVenta,
                resultado.IdVenta,
                true);

            string token = UrlProtector.Cifrar(resultado.IdVenta.ToString());

            TempData["Mensaje"] = resultado.Mensaje;

            return new JsonResult(new
            {
                exito = true,
                mensaje = resultado.Mensaje,
                urlPdf = Url.Page("/VentaComprobante", "Pdf", new { token })
            });
        }

        private RegistrarVentaApi ConstruirSolicitud()
        {
            // El estado del pago no se toma del cliente: lo fija el servidor.
            // La clave se prefija con la operación para no colisionar con la
            // anulación y se conserva durante los reintentos de la página.
            string clave = string.IsNullOrWhiteSpace(ClaveIdempotencia)
                ? Guid.NewGuid().ToString("N")
                : ClaveIdempotencia.Trim();

            return new RegistrarVentaApi
            {
                IdCliente = IdCliente,
                MetodoPago = MetodoPago,
                EstadoPago = EstadoPago.Pagado,
                ClaveIdempotencia = $"venta:registrar:{clave}",
                Lineas = Lineas
                    .Select(l => new LineaVentaApi
                    {
                        IdProducto = l.IdProducto,
                        Cantidad = l.Cantidad
                    })
                    .ToList()
            };
        }
    }
}
