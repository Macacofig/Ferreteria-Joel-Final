using MicroServicioProductos.Aplicacion.Modelos;
using MicroServicioProductos.Aplicacion.Puertos;
using MicroServicioProductos.Dominio.Entidades;
using MicroServicioProductos.Dominio.Resultados;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroServicioProductos.Controllers;

/// <summary>Adaptador HTTP de los casos de uso de productos.</summary>
[ApiController]
[Route("api/productos")]
[Authorize]
public sealed class ProductosController : ControladorBaseApi
{
    private readonly IServicioProductos _servicio;

    public ProductosController(IServicioProductos servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] string? ordenarPor,
        [FromQuery] string? direccion,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken ct = default)
    {
        Result<IReadOnlyList<Producto>> resultado =
            await _servicio.ListarAsync(
                ordenarPor, direccion, incluirInactivos, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        return OkDatos(resultado.Valor!
            .Select(MapeosProducto.AResponse)
            .ToList());
    }

    [HttpGet("siguiente-codigo")]
    public async Task<IActionResult> ObtenerSiguienteCodigo(
        CancellationToken ct = default)
    {
        Result<string> resultado =
            await _servicio.ObtenerSiguienteCodigoAsync(ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        return OkDatos(
            new { codigo = resultado.Valor! });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(
        int id,
        CancellationToken ct = default)
    {
        Result<Producto> resultado =
            await _servicio.ObtenerPorIdAsync(id, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        return OkDatos(
            MapeosProducto.AResponse(resultado.Valor!));
    }

    [HttpPost]
    public async Task<IActionResult> Crear(
        [FromBody] CrearProductoRequest solicitud,
        CancellationToken ct = default)
    {
        Result<int> resultado = await _servicio.CrearAsync(solicitud, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        int idProducto = resultado.Valor!;

        return CreatedAtAction(
            nameof(Obtener),
            new { id = idProducto },
            new { idProducto, mensaje = resultado.Mensaje });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(
        int id,
        [FromBody] ActualizarProductoRequest solicitud,
        CancellationToken ct = default)
    {
        Result resultado = await _servicio.ActualizarAsync(id, solicitud, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        return Ok(new { mensaje = resultado.Mensaje });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DarDeBaja(
        int id,
        CancellationToken ct = default)
    {
        Result resultado = await _servicio.DarDeBajaAsync(id, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        return Ok(new { mensaje = resultado.Mensaje });
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(
        int id,
        CancellationToken ct = default)
    {
        Result resultado = await _servicio.ReactivarAsync(id, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        return Ok(new { mensaje = resultado.Mensaje });
    }

    // ===================== Búsqueda y catálogo (para MicroServicioVentas) =====================

    /// <summary>Busca productos por código o nombre.</summary>
    /// <response code="200">{productos:[{id,codigo,nombre,unidad,precio,stock}]}</response>
    [HttpGet("buscar")]
    public async Task<IActionResult> Buscar(
        [FromQuery] string termino = "",
        CancellationToken ct = default)
    {
        Result<IReadOnlyList<Producto>> resultado =
            await _servicio.ListarAsync(null, null, false, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        string filtro = (termino ?? string.Empty).Trim().ToLowerInvariant();

        var productos = resultado.Valor!
            .Where(p =>
                string.IsNullOrWhiteSpace(filtro) ||
                p.Codigo.ToLowerInvariant().Contains(filtro) ||
                p.Nombre.ToLowerInvariant().Contains(filtro))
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

    /// <summary>Catálogo de productos para la selección en la venta.</summary>
    /// <response code="200">{productos:[{id,codigo,nombre,marca,categoria,unidad,precio,stock,activo}]}</response>
    [HttpGet("catalogo")]
    public async Task<IActionResult> Catalogo(
        [FromQuery] bool soloActivos = false,
        CancellationToken ct = default)
    {
        Result<IReadOnlyList<Producto>> resultado =
            await _servicio.ListarAsync(null, null, !soloActivos, ct);

        if (resultado.EsFallo)
        {
            return ResponderFallo(resultado);
        }

        var productos = resultado.Valor!
            .Select(p => new
            {
                id = p.IdProducto,
                codigo = p.Codigo,
                nombre = p.Nombre,
                descripcion = p.Descripcion,
                marca = p.MarcaNombre ?? string.Empty,
                categoria = p.CategoriaNombre ?? string.Empty,
                unidad = p.UnidadMedida,
                precio = p.PrecioVenta,
                stock = p.CantidadStock,
                estado = p.Estado,
                activo = p.Estado == 1
            })
            .ToList();

        return Ok(new { productos });
    }
}
