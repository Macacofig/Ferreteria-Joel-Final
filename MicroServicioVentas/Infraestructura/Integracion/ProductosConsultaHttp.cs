using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Infraestructura.Integracion;

/// <summary>
/// Adaptador HTTP hacia MicroServicioProductos. Ventas reexpone la búsqueda y
/// el catálogo para que el frontend no conozca las rutas internas.
/// </summary>
public sealed class ProductosConsultaHttp : IProductosConsulta
{
    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    private readonly HttpClient _http;

    public ProductosConsultaHttp(HttpClient http)
    {
        _http = http;
    }

    public async Task<Result<IReadOnlyList<ProductoConsulta>>> BuscarAsync(
        string termino,
        string? token,
        CancellationToken ct = default)
    {
        string ruta =
            $"api/productos/buscar?termino={Uri.EscapeDataString(termino ?? string.Empty)}";

        Result<RespuestaProductos> respuesta =
            await EnviarAsync<RespuestaProductos>(HttpMethod.Get, ruta, token, null, ct);

        if (respuesta.EsFallo)
        {
            return Result.Fallo<IReadOnlyList<ProductoConsulta>>(
                respuesta.Error, respuesta.TipoError);
        }

        List<ProductoConsulta> productos = (respuesta.Valor?.Productos ?? new())
            .Select(AModelo)
            .ToList();

        return Result.Ok<IReadOnlyList<ProductoConsulta>>(productos);
    }

    public async Task<Result<IReadOnlyList<ProductoConsulta>>> CatalogoAsync(
        bool soloActivos,
        string? token,
        CancellationToken ct = default)
    {
        string ruta = $"api/productos/catalogo?soloActivos={soloActivos}";

        Result<RespuestaProductos> respuesta =
            await EnviarAsync<RespuestaProductos>(HttpMethod.Get, ruta, token, null, ct);

        if (respuesta.EsFallo)
        {
            return Result.Fallo<IReadOnlyList<ProductoConsulta>>(
                respuesta.Error, respuesta.TipoError);
        }

        List<ProductoConsulta> productos = (respuesta.Valor?.Productos ?? new())
            .Select(AModelo)
            .ToList();

        return Result.Ok<IReadOnlyList<ProductoConsulta>>(productos);
    }

    public async Task<Result<ProductoConsulta>> ObtenerAsync(
        int idProducto,
        string? token,
        CancellationToken ct = default)
    {
        // El endpoint GET /api/productos/{id} devuelve el DTO del producto
        // directamente (sin envoltorio), a diferencia de buscar/catálogo.
        using HttpRequestMessage peticion = new(
            HttpMethod.Get, $"api/productos/{idProducto}");

        if (!string.IsNullOrWhiteSpace(token))
        {
            peticion.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        using HttpResponseMessage respuesta =
            await _http.SendAsync(peticion, ct);

        string texto = await respuesta.Content.ReadAsStringAsync(ct);

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return Result.Fallo<ProductoConsulta>(
                LeerMensaje(texto) ?? "El producto no existe.",
                TipoError.NoEncontrado);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return Result.Fallo<ProductoConsulta>(
                LeerMensaje(texto) ?? "El servicio de productos no está disponible.",
                respuesta.StatusCode is HttpStatusCode.BadRequest
                    or HttpStatusCode.Conflict
                    ? TipoError.Validacion
                    : TipoError.Comunicacion);
        }

        ProductoApiIntegracion? producto = Deserializar<ProductoApiIntegracion>(texto);

        // Compatibilidad por si la respuesta viniera envuelta.
        if (producto is null || producto.IdResuelto <= 0)
        {
            RespuestaProducto? envuelta = Deserializar<RespuestaProducto>(texto);
            producto = envuelta?.Producto;
        }

        return producto is null || producto.IdResuelto <= 0
            ? Result.Fallo<ProductoConsulta>(
                "El producto no existe.", TipoError.NoEncontrado)
            : Result.Ok(AModelo(producto));
    }

    private async Task<Result<T>> EnviarAsync<T>(
        HttpMethod metodo,
        string ruta,
        string? token,
        object? cuerpo,
        CancellationToken ct)
    {
        using HttpRequestMessage peticion = new(metodo, ruta);

        if (!string.IsNullOrWhiteSpace(token))
        {
            peticion.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        if (cuerpo is not null)
        {
            peticion.Content = JsonContent.Create(cuerpo);
        }

        using HttpResponseMessage respuesta =
            await _http.SendAsync(peticion, ct);

        string texto = await respuesta.Content.ReadAsStringAsync(ct);

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return Result.Fallo<T>(
                LeerMensaje(texto) ?? "El producto no existe.",
                TipoError.NoEncontrado);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return Result.Fallo<T>(
                LeerMensaje(texto) ??
                "El servicio de productos no está disponible.",
                respuesta.StatusCode is HttpStatusCode.BadRequest
                    or HttpStatusCode.Conflict
                    ? TipoError.Validacion
                    : TipoError.Comunicacion);
        }

        T? contenido = Deserializar<T>(texto);

        return contenido is null
            ? Result.Fallo<T>(
                "El servicio de productos devolvió una respuesta vacía.",
                TipoError.Comunicacion)
            : Result.Ok(contenido);
    }

    private static ProductoConsulta AModelo(ProductoApiIntegracion producto) => new()
    {
        IdProducto = producto.IdResuelto,
        Codigo = producto.Codigo,
        Nombre = producto.Nombre,
        Descripcion = producto.Descripcion,
        Marca = producto.MarcaResuelta,
        Categoria = producto.CategoriaResuelta,
        UnidadMedida = producto.UnidadResuelta,
        PrecioVenta = producto.PrecioResuelto,
        CantidadStock = producto.StockResuelto,
        Estado = producto.Estado
    };

    private static T? Deserializar<T>(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(texto, OpcionesJson);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string? LeerMensaje(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        try
        {
            using JsonDocument documento = JsonDocument.Parse(texto);

            if (documento.RootElement.ValueKind == JsonValueKind.Object
                && documento.RootElement.TryGetProperty(
                    "mensaje", out JsonElement mensaje)
                && mensaje.ValueKind == JsonValueKind.String)
            {
                return mensaje.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private sealed class RespuestaProductos
    {
        public bool Exitoso { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public List<ProductoApiIntegracion>? Productos { get; set; }
    }

    private sealed class RespuestaProducto
    {
        public bool Exitoso { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public ProductoApiIntegracion? Producto { get; set; }
    }
}