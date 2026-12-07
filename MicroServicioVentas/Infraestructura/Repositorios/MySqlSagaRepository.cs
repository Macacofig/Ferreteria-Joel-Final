using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Conexion;
using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Repositorios;

/// <summary>
/// Persistencia del estado de las sagas orquestadas. Permite reconstruir el
/// proceso después de una caída del servicio.
/// </summary>
public sealed class MySqlSagaRepository : IRepositorioSaga
{
    private readonly IMySqlUnitOfWork _unidad;

    public MySqlSagaRepository(IMySqlUnitOfWork unidad)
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

    public async Task<long> InsertarAsync(
        SagaState saga,
        CancellationToken ct = default)
    {
        const string query = @"
            INSERT INTO saga_state
            (
                CorrelationId, Tipo, Estado, PasoActual, IdVenta, Payload,
                Intentos, UltimoError, FechaCreacion, FechaActualizacion
            )
            VALUES
            (
                @correlationId, @tipo, @estado, @pasoActual, @idVenta, @payload,
                @intentos, @ultimoError, @fechaCreacion, @fechaActualizacion
            )";

        using MySqlCommand command = CrearComando(query);

        command.Parameters.AddWithValue("@correlationId", saga.CorrelationId);
        command.Parameters.AddWithValue("@tipo", saga.Tipo);
        command.Parameters.AddWithValue("@estado", saga.Estado);
        command.Parameters.AddWithValue("@pasoActual", saga.PasoActual);
        command.Parameters.AddWithValue("@idVenta", saga.IdVenta);
        command.Parameters.AddWithValue("@payload", saga.Payload);
        command.Parameters.AddWithValue("@intentos", saga.Intentos);
        command.Parameters.AddWithValue(
            "@ultimoError", (object?)saga.UltimoError ?? DBNull.Value);
        command.Parameters.AddWithValue("@fechaCreacion", saga.FechaCreacion);
        command.Parameters.AddWithValue(
            "@fechaActualizacion", saga.FechaActualizacion);

        await command.ExecuteNonQueryAsync(ct);

        saga.IdSaga = command.LastInsertedId;
        return saga.IdSaga;
    }

    public Task<SagaState?> ObtenerPorCorrelationAsync(
        string correlationId,
        CancellationToken ct = default) =>
        ObtenerUnoAsync(
            @"
            SELECT IdSaga, CorrelationId, Tipo, Estado, PasoActual, IdVenta,
                   Payload, Intentos, UltimoError, FechaCreacion, FechaActualizacion
            FROM saga_state
            WHERE CorrelationId = @valor
            LIMIT 1",
            "@valor",
            correlationId,
            ct);

    public Task<SagaState?> ObtenerPorVentaYTipoAsync(
        int idVenta,
        string tipo,
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT IdSaga, CorrelationId, Tipo, Estado, PasoActual, IdVenta,
                   Payload, Intentos, UltimoError, FechaCreacion, FechaActualizacion
            FROM saga_state
            WHERE IdVenta = @id AND Tipo = @tipo
            ORDER BY IdSaga DESC
            LIMIT 1";

        return ObtenerUnoAsync(query, "@id", idVenta, ct, tipo);
    }

    private async Task<SagaState?> ObtenerUnoAsync(
        string query,
        string parametro,
        object valor,
        CancellationToken ct,
        string? tipo = null)
    {
        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue(parametro, valor);

        if (tipo is not null)
        {
            command.Parameters.AddWithValue("@tipo", tipo);
        }

        using MySqlDataReader reader =
            (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        return await reader.ReadAsync(ct) ? Mapear(reader) : null;
    }

    public async Task ActualizarAsync(
        SagaState saga,
        CancellationToken ct = default)
    {
        const string query = @"
            UPDATE saga_state
            SET Estado = @estado,
                PasoActual = @pasoActual,
                Payload = @payload,
                Intentos = @intentos,
                UltimoError = @ultimoError,
                FechaActualizacion = @fechaActualizacion
            WHERE IdSaga = @id";

        using MySqlCommand command = CrearComando(query);

        command.Parameters.AddWithValue("@id", saga.IdSaga);
        command.Parameters.AddWithValue("@estado", saga.Estado);
        command.Parameters.AddWithValue("@pasoActual", saga.PasoActual);
        command.Parameters.AddWithValue("@payload", saga.Payload);
        command.Parameters.AddWithValue("@intentos", saga.Intentos);
        command.Parameters.AddWithValue(
            "@ultimoError", (object?)saga.UltimoError ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "@fechaActualizacion", saga.FechaActualizacion);

        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<SagaState>> ObtenerPendientesAsync(
        DateTime anterioresA,
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT IdSaga, CorrelationId, Tipo, Estado, PasoActual, IdVenta,
                   Payload, Intentos, UltimoError, FechaCreacion, FechaActualizacion
            FROM saga_state
            WHERE Estado IN ('Pendiente', 'Compensando')
              AND FechaActualizacion < @limite
            ORDER BY IdSaga ASC";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@limite", anterioresA);

        using MySqlDataReader reader =
            (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        List<SagaState> sagas = new();

        while (await reader.ReadAsync(ct))
        {
            sagas.Add(Mapear(reader));
        }

        return sagas;
    }

    private static SagaState Mapear(MySqlDataReader reader) => new()
    {
        IdSaga = Convert.ToInt64(reader["IdSaga"]),
        CorrelationId = Texto(reader, "CorrelationId"),
        Tipo = Texto(reader, "Tipo"),
        Estado = Texto(reader, "Estado"),
        PasoActual = Texto(reader, "PasoActual"),
        IdVenta = Convert.ToInt32(reader["IdVenta"]),
        Payload = Texto(reader, "Payload"),
        Intentos = Convert.ToInt32(reader["Intentos"]),
        UltimoError =
            reader["UltimoError"] is DBNull
                ? null
                : reader["UltimoError"] as string,
        FechaCreacion = Convert.ToDateTime(reader["FechaCreacion"]),
        FechaActualizacion = Convert.ToDateTime(reader["FechaActualizacion"])
    };

    private static string Texto(MySqlDataReader reader, string nombre) =>
        reader[nombre] as string ?? string.Empty;
}
