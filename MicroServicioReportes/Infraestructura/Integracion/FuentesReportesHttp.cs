using System.Net.Http.Headers;
using System.Text.Json;
using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;

namespace MicroServicioReportes.Infraestructura.Integracion;

public sealed class DependenciaReporteException(string servicio, int estado)
    : Exception($"No se pudo consultar {servicio}.")
{
    public int Estado { get; } = estado;
}

public static class ConsultaReporteHttp
{
    public static async Task<T> ObtenerAsync<T>(
        HttpClient http, string ruta, string token, string servicio, CancellationToken ct)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        // ResponseContentRead incluye la lectura del cuerpo dentro del timeout de resiliencia.
        using var respuesta = await http.SendAsync(peticion, ct);
        if (!respuesta.IsSuccessStatusCode)
            throw new DependenciaReporteException(servicio, (int)respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<T>(ct)
            ?? throw new JsonException($"Respuesta vacía de {servicio}.");
    }
}

public sealed class FuenteInventarioHttp(HttpClient http) : IFuenteInventario
{
    public sealed record Catalogo(List<ProductoInventario> Productos);

    public async Task<IReadOnlyList<ProductoInventario>> ObtenerAsync(string token, CancellationToken ct) =>
        (await ConsultaReporteHttp.ObtenerAsync<Catalogo>(http,
            "api/productos/catalogo?soloActivos=true", token, "Productos", ct)).Productos
        ?? throw new JsonException("El catálogo no contiene productos.");
}

public sealed class FuenteVentasHttp(HttpClient http) : IFuenteVentas
{
    public sealed record Resumen(List<VentaProducto> Filas);

    public async Task<IReadOnlyList<VentaProducto>> ObtenerAsync(
        int cantidadMinima, string metodoPago, string token, CancellationToken ct) =>
        (await ConsultaReporteHttp.ObtenerAsync<Resumen>(http,
            $"api/ventas/por-producto?cantidadMinima={cantidadMinima}&metodoPago={Uri.EscapeDataString(metodoPago)}",
            token, "Ventas", ct)).Filas
        ?? throw new JsonException("La respuesta de Ventas no contiene filas.");
}
