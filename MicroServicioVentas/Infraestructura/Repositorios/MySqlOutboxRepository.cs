using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Aplicacion.Utilidades;
using MicroServicioVentas.Infraestructura.Conexion;
using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Repositorios;

/// <summary>
/// Tabla técnica Outbox. El evento se inserta en la misma transacción local que
/// la venta y un publicador en segundo plano lo envía a RabbitMQ.
/// </summary>
public sealed class MySqlOutboxRepository : IRepositorioOutbox
{
    private readonly IMySqlUnitOfWork _unidad;

    public MySqlOutboxRepository(IMySqlUnitOfWork unidad)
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
        EventoOutbox evento,
        CancellationToken ct = default)
    {
        const string query = @"
            INSERT INTO outbox
            (
                TipoEvento, RoutingKey, ContenidoEvento, Estado,
                FechaCreacion, NumeroIntentos, CorrelationId, UltimoError
            )
            VALUES
            (
                @tipoEvento, @routingKey, @contenidoEvento, @estado,
                @fechaCreacion, @numeroIntentos, @correlationId, @ultimoError
            )";

        using MySqlCommand command = CrearComando(query);

        command.Parameters.AddWithValue("@tipoEvento", evento.TipoEvento);
        command.Parameters.AddWithValue("@routingKey", evento.RoutingKey);
        command.Parameters.AddWithValue("@contenidoEvento", evento.ContenidoEvento);
        command.Parameters.AddWithValue("@estado", evento.Estado);
        command.Parameters.AddWithValue("@fechaCreacion", evento.FechaCreacion);
        command.Parameters.AddWithValue("@numeroIntentos", evento.NumeroIntentos);
        command.Parameters.AddWithValue(
            "@correlationId", evento.CorrelationId ?? string.Empty);
        command.Parameters.AddWithValue(
            "@ultimoError", (object?)evento.UltimoError ?? DBNull.Value);

        await command.ExecuteNonQueryAsync(ct);

        evento.Id = command.LastInsertedId;
        return evento.Id;
    }

    public async Task<IReadOnlyList<EventoOutbox>> ObtenerPendientesAsync(
        int maximo,
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT Id, TipoEvento, RoutingKey, ContenidoEvento, Estado,
                   FechaCreacion, FechaPublicacion, NumeroIntentos,
                   CorrelationId, UltimoError
            FROM outbox
            WHERE Estado = 'Pendiente'
            ORDER BY Id ASC
            LIMIT @maximo";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@maximo", maximo);

        using MySqlDataReader reader =
            (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        List<EventoOutbox> eventos = new();

        while (await reader.ReadAsync(ct))
        {
            eventos.Add(new EventoOutbox
            {
                Id = Convert.ToInt64(reader["Id"]),
                TipoEvento = Texto(reader, "TipoEvento"),
                RoutingKey = Texto(reader, "RoutingKey"),
                ContenidoEvento = Texto(reader, "ContenidoEvento"),
                Estado = Texto(reader, "Estado"),
                FechaCreacion = Convert.ToDateTime(reader["FechaCreacion"]),
                FechaPublicacion =
                    reader["FechaPublicacion"] is DateTime publicacion
                        ? publicacion
                        : null,
                NumeroIntentos = Convert.ToInt32(reader["NumeroIntentos"]),
                CorrelationId = Texto(reader, "CorrelationId"),
                UltimoError =
                    reader["UltimoError"] is DBNull
                        ? null
                        : reader["UltimoError"] as string
            });
        }

        return eventos;
    }

    public async Task MarcarPublicadoAsync(
        long id,
        CancellationToken ct = default)
    {
        const string query = @"
            UPDATE outbox
            SET Estado = 'Publicado',
                FechaPublicacion = @fecha
            WHERE Id = @id";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@fecha", FechaBolivia.Ahora());

        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task RegistrarIntentoFallidoAsync(
        long id,
        string error,
        int maximoIntentos,
        CancellationToken ct = default)
    {
        // Si supera el máximo de intentos el evento queda en Error para que no
        // bloquee la cola; el historial permanece consultable.
        const string query = @"
            UPDATE outbox
            SET NumeroIntentos = NumeroIntentos + 1,
                UltimoError = @error,
                Estado = CASE
                    WHEN NumeroIntentos + 1 >= @maximo THEN 'Error'
                    ELSE 'Pendiente'
                END
            WHERE Id = @id";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@error", Limitar(error, 1000));
        command.Parameters.AddWithValue("@maximo", maximoIntentos);

        await command.ExecuteNonQueryAsync(ct);
    }

    private static string Texto(MySqlDataReader reader, string nombre) =>
        reader[nombre] as string ?? string.Empty;

    private static string Limitar(string texto, int maximo) =>
        texto.Length <= maximo ? texto : texto[..maximo];
}
