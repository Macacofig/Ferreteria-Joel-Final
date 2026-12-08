using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Aplicacion.Utilidades;
using MicroServicioVentas.Infraestructura.Conexion;
using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Repositorios;

/// <summary>
/// Idempotencia de los consumidores de Ventas. El registro se coordina con la
/// transacción del efecto para que una entrega repetida de RabbitMQ no vuelva
/// a aplicarlo.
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

    public async Task RegistrarAsync(
        string clave,
        string tipoEvento,
        CancellationToken ct = default)
    {
        // INSERT IGNORE: si dos entregas llegan a la vez, solo una gana la
        // clave y las demás esperan al commit de la primera.
        const string query = @"
            INSERT IGNORE INTO idempotencia (Clave, TipoEvento, FechaRegistro)
            VALUES (@clave, @tipoEvento, @fecha)";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@clave", clave);
        command.Parameters.AddWithValue("@tipoEvento", tipoEvento);
        command.Parameters.AddWithValue("@fecha", FechaBolivia.Ahora());

        await command.ExecuteNonQueryAsync(ct);
    }
}
