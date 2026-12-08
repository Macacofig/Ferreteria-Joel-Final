using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Aplicacion.Utilidades;
using MicroServicioVentas.Infraestructura.Conexion;
using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Repositorios;

/// <summary>
/// Idempotencia de los casos de uso y de los consumidores de Ventas. El
/// registro se coordina con la transacción del efecto para que un reintento de
/// red, un doble clic o una entrega repetida de RabbitMQ no vuelva a aplicarlo.
/// </summary>
public sealed class MySqlIdempotenciaRepository : IRepositorioIdempotencia
{
    private readonly IMySqlUnitOfWork _unidad;

    public MySqlIdempotenciaRepository(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    private MySqlCommand CrearComando(string sql)
    {
        MySqlCommand command = _unidad.Connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = _unidad.Transaction;
        return command;
    }

    public async Task<bool> ExisteAsync(
        string clave,
        CancellationToken ct = default)
    {
        const string query =
            "SELECT 1 FROM idempotencia WHERE Clave = @clave LIMIT 1";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@clave", clave);

        return await command.ExecuteScalarAsync(ct) is not null;
    }

    public async Task<RegistroIdempotencia?> ObtenerAsync(
        string clave,
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT Clave, TipoEvento, Estado, Respuesta,
                   FechaRegistro, FechaActualizacion
            FROM idempotencia
            WHERE Clave = @clave
            LIMIT 1";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@clave", clave);

        await using var reader = await command.ExecuteReaderAsync(ct);

        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new RegistroIdempotencia
        {
            Clave = reader.GetString(0),
            TipoEvento = reader.GetString(1),
            Estado = reader.IsDBNull(2)
                ? EstadosIdempotencia.EnProceso
                : reader.GetString(2),
            Respuesta = reader.IsDBNull(3)
                ? null
                : reader.GetString(3),
            FechaRegistro = reader.GetDateTime(4),
            FechaActualizacion = reader.IsDBNull(5)
                ? null
                : reader.GetDateTime(5)
        };
    }

    public async Task<bool> RegistrarSiNoExisteAsync(
        string clave,
        string tipoEvento,
        CancellationToken ct = default)
    {
        // INSERT IGNORE: si dos peticiones llegan a la vez, solo una gana la
        // clave y las demás esperan al commit de la primera.
        const string query = @"
            INSERT IGNORE INTO idempotencia
                (Clave, TipoEvento, Estado, FechaRegistro, FechaActualizacion)
            VALUES
                (@clave, @tipoEvento, @estado, @fecha, @fecha)";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@clave", clave);
        command.Parameters.AddWithValue("@tipoEvento", tipoEvento);
        command.Parameters.AddWithValue(
            "@estado", EstadosIdempotencia.EnProceso);
        command.Parameters.AddWithValue("@fecha", FechaBolivia.Ahora());

        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task ActualizarResultadoAsync(
        string clave,
        string estado,
        string? respuesta,
        CancellationToken ct = default)
    {
        const string query = @"
            UPDATE idempotencia
            SET Estado = @estado,
                Respuesta = @respuesta,
                FechaActualizacion = @fecha
            WHERE Clave = @clave";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@clave", clave);
        command.Parameters.AddWithValue("@estado", estado);
        command.Parameters.AddWithValue(
            "@respuesta", (object?)respuesta ?? DBNull.Value);
        command.Parameters.AddWithValue("@fecha", FechaBolivia.Ahora());

        await command.ExecuteNonQueryAsync(ct);
    }

    public Task RegistrarAsync(
        string clave,
        string tipoEvento,
        CancellationToken ct = default) =>
        RegistrarSiNoExisteAsync(clave, tipoEvento, ct);

    public async Task<bool> ReclamarAsync(
        string clave,
        string tipoEvento,
        TimeSpan vigenciaEnProceso,
        CancellationToken ct = default)
    {
        DateTime ahora = FechaBolivia.Ahora();
        DateTime limite = ahora.Subtract(vigenciaEnProceso);

        // Reclama un intento fallido o abandonado. La condición de tiempo se
        // evalúa dentro del UPDATE, de modo que dos reintentos simultáneos no
        // pueden ganar la misma clave: el segundo ya encuentra la fila fresca.
        const string actualizar = @"
            UPDATE idempotencia
            SET Estado = @estado,
                Respuesta = NULL,
                FechaActualizacion = @fecha
            WHERE Clave = @clave
              AND (Estado = @fallido
                   OR (Estado = @enProceso AND FechaActualizacion < @limite))";

        using (MySqlCommand update = CrearComando(actualizar))
        {
            update.Parameters.AddWithValue("@clave", clave);
            update.Parameters.AddWithValue(
                "@estado", EstadosIdempotencia.EnProceso);
            update.Parameters.AddWithValue("@fecha", ahora);
            update.Parameters.AddWithValue(
                "@fallido", EstadosIdempotencia.Fallido);
            update.Parameters.AddWithValue(
                "@enProceso", EstadosIdempotencia.EnProceso);
            update.Parameters.AddWithValue("@limite", limite);

            if (await update.ExecuteNonQueryAsync(ct) > 0)
            {
                return true;
            }
        }

        // No había fila reutilizable: solo una inserción puede ganar la clave.
        return await RegistrarSiNoExisteAsync(clave, tipoEvento, ct);
    }
}
