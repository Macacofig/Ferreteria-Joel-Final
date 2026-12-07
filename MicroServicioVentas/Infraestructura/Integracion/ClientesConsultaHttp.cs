using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Infraestructura.Integracion;

/// <summary>
/// Adaptador HTTP hacia MicroServicioClientes. Ventas reexpone la búsqueda y el
/// alta de clientes para que el frontend no conozca las rutas internas.
/// </summary>
public sealed class ClientesConsultaHttp : IClientesConsulta
{
    private static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    private readonly HttpClient _http;

    public ClientesConsultaHttp(HttpClient http)
    {
        _http = http;
    }

    public async Task<Result<IReadOnlyList<ClienteConsulta>>> BuscarAsync(
        string termino,
        string? token,
        CancellationToken ct = default)
    {
        string ruta =
            $"api/clientes?buscar={Uri.EscapeDataString(termino ?? string.Empty)}" +
            "&soloActivos=true";

        Result<RespuestaClientes> respuesta =
            await EnviarAsync<RespuestaClientes>(
                HttpMethod.Get, ruta, token, null, ct);

        if (respuesta.EsFallo)
        {
            return Result.Fallo<IReadOnlyList<ClienteConsulta>>(
                respuesta.Error, respuesta.TipoError);
        }

        List<ClienteConsulta> clientes = (respuesta.Valor?.Datos ?? new())
            .Select(AModelo)
            .ToList();

        return Result.Ok<IReadOnlyList<ClienteConsulta>>(clientes);
    }

    public async Task<Result<ClienteConsulta>> ObtenerAsync(
        int idCliente,
        string? token,
        CancellationToken ct = default)
    {
        Result<RespuestaCliente> respuesta =
            await EnviarAsync<RespuestaCliente>(
                HttpMethod.Get,
                $"api/clientes/{idCliente}",
                token,
                null,
                ct);

        if (respuesta.EsFallo)
        {
            return Result.Fallo<ClienteConsulta>(
                respuesta.Error, respuesta.TipoError);
        }

        ClienteExterno? cliente = respuesta.Valor?.Datos;

        return cliente is null
            ? Result.Fallo<ClienteConsulta>(
                "El cliente no existe.", TipoError.NoEncontrado)
            : Result.Ok(AModelo(cliente));
    }

    public async Task<Result<ClienteConsulta>> CrearAsync(
        DatosClienteNuevo datos,
        string? token,
        CancellationToken ct = default)
    {
        var cuerpo = new
        {
            ci = datos.Ci,
            extension = datos.Extension,
            nombre = datos.Nombre,
            apellido = datos.Apellido
        };

        Result<RespuestaCliente> respuesta =
            await EnviarAsync<RespuestaCliente>(
                HttpMethod.Post,
                "api/clientes",
                token,
                cuerpo,
                ct);

        if (respuesta.EsFallo)
        {
            return Result.Fallo<ClienteConsulta>(
                respuesta.Error, respuesta.TipoError);
        }

        ClienteExterno? cliente = respuesta.Valor?.Datos;

        return cliente is null
            ? Result.Fallo<ClienteConsulta>(
                "El servicio de clientes no devolvió el cliente creado.",
                TipoError.Comunicacion)
            : Result.Ok(AModelo(cliente));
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
                LeerMensaje(texto) ?? "El cliente no existe.",
                TipoError.NoEncontrado);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return Result.Fallo<T>(
                LeerMensaje(texto) ??
                "El servicio de clientes no está disponible.",
                respuesta.StatusCode is HttpStatusCode.BadRequest
                    or HttpStatusCode.Conflict
                    ? TipoError.Validacion
                    : TipoError.Comunicacion);
        }

        T? contenido = Deserializar<T>(texto);

        return contenido is null
            ? Result.Fallo<T>(
                "El servicio de clientes devolvió una respuesta vacía.",
                TipoError.Comunicacion)
            : Result.Ok(contenido);
    }

    private static ClienteConsulta AModelo(ClienteExterno cliente) => new()
    {
        IdCliente = cliente.IdCliente,
        Ci = cliente.Ci,
        Extension = cliente.Extension,
        Nombre = cliente.Nombre,
        Apellido = cliente.Apellido,
        Activo = cliente.Activo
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

    private sealed class RespuestaClientes
    {
        public bool Exitoso { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public List<ClienteExterno>? Datos { get; set; }
    }

    private sealed class RespuestaCliente
    {
        public bool Exitoso { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public ClienteExterno? Datos { get; set; }
    }

    private sealed class ClienteExterno
    {
        public int IdCliente { get; set; }

        public int? Ci { get; set; }

        public string? Extension { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;
    }
}
