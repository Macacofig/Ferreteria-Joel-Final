using System;

namespace MicroServicioProductos.Aplicacion.Utilidades;

/// <summary>
/// Fecha y hora de Bolivia (UTC-4, sin horario de verano).
/// Prueba "SA Western Standard Time" (Windows) y, como alternativa,
/// "America/La_Paz" (Docker/Linux).
/// </summary>
public static class FechaBolivia
{
    private static readonly TimeZoneInfo _zona;

    static FechaBolivia()
    {
        foreach (string id in new[] { "SA Western Standard Time", "America/La_Paz" })
        {
            try
            {
                _zona = TimeZoneInfo.FindSystemTimeZoneById(id);
                return;
            }
            catch
            {
            }
        }

        _zona = TimeZoneInfo.Utc;
    }

    public static DateTime Ahora() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _zona);
}
