
namespace MicroServicioProveedores.Comun;

public static class FechaBolivia
{
    private static readonly TimeZoneInfo ZonaBolivia =
        TimeZoneInfo.CreateCustomTimeZone(
            "Bolivia",
            TimeSpan.FromHours(-4),
            "Hora de Bolivia",
            "Hora de Bolivia"
        );

    public static DateTime Ahora()
    {
        // Obtener el instante actual en UTC.
        DateTime utc = DateTime.UtcNow;

        // Convertir a la hora del reloj boliviano.
        DateTime bolivia = TimeZoneInfo.ConvertTimeFromUtc(
            utc,
            ZonaBolivia
        );

        // IMPORTANTE:
        // Etiquetar la hora boliviana como UTC SIN modificar sus números.
        // Así MongoDB no vuelve a convertirla al serializar.
        return DateTime.SpecifyKind(
            bolivia,
            DateTimeKind.Utc
        );
    }
}
