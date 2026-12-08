using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Utilidades;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Utilidades compartidas por los procesos de registro y anulación para
/// interpretar las claves de idempotencia y su respuesta persistida.
/// </summary>
internal static class IdempotenciaVentas
{
    public static readonly TimeSpan VigenciaEnProceso =
        TimeSpan.FromMinutes(2);

    public static readonly JsonSerializerOptions OpcionesJson =
        new(JsonSerializerDefaults.Web);

    public static string NormalizarClave(string? clave)
    {
        string texto = string.IsNullOrWhiteSpace(clave)
            ? Guid.NewGuid().ToString("N")
            : clave.Trim();

        if (texto.Length <= 128)
        {
            return texto;
        }

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
    }

    public static bool EstaCompletada(RegistroIdempotencia? registro) =>
        registro is not null
        && string.Equals(
            registro.Estado,
            EstadosIdempotencia.Completado,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Una operación pendiente o recién iniciada no debe repetirse. Pasado el
    /// margen de la saga, un registro "EnProceso" se considera abandonado y
    /// permite el reintento.
    /// </summary>
    public static bool DebeBloquear(RegistroIdempotencia registro)
    {
        if (string.Equals(
                registro.Estado,
                EstadosIdempotencia.Pendiente,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.Equals(
                registro.Estado,
                EstadosIdempotencia.EnProceso,
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        DateTime referencia =
            registro.FechaActualizacion ?? registro.FechaRegistro;

        return referencia > FechaBolivia.Ahora().Subtract(VigenciaEnProceso);
    }

    public static ResultadoVentaDto? LeerRespuesta(
        RegistroIdempotencia registro)
    {
        if (string.IsNullOrWhiteSpace(registro.Respuesta))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ResultadoVentaDto>(
                registro.Respuesta, OpcionesJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? Serializar(ResultadoVentaDto? resultado) =>
        resultado is null
            ? null
            : JsonSerializer.Serialize(resultado, OpcionesJson);
}
