using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Infraestructura.Integracion;

/// <summary>
/// Adaptador HTTP hacia MicroServicioReportes para obtener el comprobante y
/// asegurar que se haya generado.
/// </summary>
public sealed class ReportesConsultaHttp : IReportesConsulta
{
    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    private readonly HttpClient _http;

    public ReportesConsultaHttp(HttpClient http)
    {
        _http = http;
    }

    public async Task<ComprobanteVentaDto?> ObtenerComprobanteAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default)
    {
        Result<RespuestaComprobante> respuesta =
            await EnviarAsync<RespuestaComprobante>(
                HttpMethod.Get,
                $"api/reportes/comprobante/{idVenta}",
                token,
                null,
                ct);

        if (respuesta.EsFallo || respuesta.Valor?.Comprobante is null)
        {
            return null;
        }

        return respuesta.Valor.Comprobante;
    }

    public async Task<byte[]?> ObtenerComprobantePdfAsync(
        int idVenta,
        string? token,
        CancellationToken ct = default)
    {
        using HttpRequestMessage peticion = new(
            HttpMethod.Get,
            $"api/reportes/comprobante/{idVenta}/pdf");

        if (!string.IsNullOrWhiteSpace(token))
        {
            peticion.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        using HttpResponseMessage respuesta =
            await _http.SendAsync(peticion, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            return null;
        }

        return await respuesta.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task<bool> GuardarComprobanteAsync(
        ComprobanteVentaDto comprobante,
        string? token,
        CancellationToken ct = default)
    {
        Result<RespuestaGenerica> respuesta =
            await EnviarAsync<RespuestaGenerica>(
                HttpMethod.Post,
                "api/reportes/comprobante",
                token,
                comprobante,
                ct);

        return !respuesta.EsFallo && respuesta.Valor?.Exitoso == true;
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

        if (!respuesta.IsSuccessStatusCode)
        {
            return Result.Fallo<T>(
                LeerMensaje(texto) ?? "El servicio de reportes no está disponible.",
                TipoError.Comunicacion);
        }

        T? contenido = Deserializar<T>(texto);

        return contenido is null
            ? Result.Fallo<T>(
                "El servicio de reportes devolvió una respuesta vacía.",
                TipoError.Comunicacion)
            : Result.Ok(contenido);
    }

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

    private sealed class RespuestaComprobante
    {
        public bool Exitoso { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public ComprobanteVentaDto? Comprobante { get; set; }
    }

    private sealed class RespuestaGenerica
    {
        public bool Exitoso { get; set; }

        public string Mensaje { get; set; } = string.Empty;
    }
}