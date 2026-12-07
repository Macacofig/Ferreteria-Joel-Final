using System.Text;
using MicroServicioClientes.Dominio.Entidades;
using MicroServicioClientes.Dominio.Puertos;
using MicroServicioClientes.Infraestructura.Conexion;
using Npgsql;

namespace MicroServicioClientes.Infraestructura.Repositorios;

/// <summary>
/// Adaptador de salida (patrón Adapter + Repository): traduce el puerto
/// <see cref="IClienteRepositorio"/> a consultas ADO.NET sobre PostgreSQL.
/// </summary>
public sealed class PostgresClienteRepositorio : IClienteRepositorio
{
    private const string Columnas = @"
        id_cliente, ci, extension, nombre, apellido, correo, telefono, direccion, activo,
        fecha_creacion, usuario_creacion, fecha_modificacion, usuario_modificacion,
        fecha_baja, usuario_baja";

    private readonly IFabricaConexion _fabrica;

    public PostgresClienteRepositorio(IFabricaConexion fabrica)
    {
        _fabrica = fabrica;
    }

    public async Task<IReadOnlyList<Cliente>> ListarAsync(FiltroClientes filtro, CancellationToken cancelacion)
    {
        await using NpgsqlConnection conexion = _fabrica.Crear();
        await conexion.OpenAsync(cancelacion);

        await using NpgsqlCommand comando = conexion.CreateCommand();

        var condiciones = new List<string>();

        if (filtro.SoloActivos)
        {
            condiciones.Add("activo = TRUE");
        }

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            condiciones.Add(
                "(COALESCE(ci::text, '') ILIKE @patron OR COALESCE(extension, '') ILIKE @patron " +
                "OR nombre ILIKE @patron OR apellido ILIKE @patron " +
                "OR COALESCE(correo, '') ILIKE @patron OR (nombre || ' ' || apellido) ILIKE @patron)");
            comando.Parameters.AddWithValue("patron", $"%{EscaparComodines(filtro.Buscar.Trim())}%");
        }

        string where = condiciones.Count == 0 ? string.Empty : "WHERE " + string.Join(" AND ", condiciones);

        // Solo se interpolan constantes de una lista blanca: nunca texto del usuario.
        string columnaOrden = filtro.OrdenarPor?.ToLowerInvariant() switch
        {
            "apellido" => "apellido",
            "ci" => "ci",
            "fecha" => "fecha_creacion",
            _ => "nombre"
        };

        string sentido = filtro.Descendente ? "DESC" : "ASC";

        comando.CommandText =
            $"SELECT {Columnas} FROM cliente {where} ORDER BY {columnaOrden} {sentido}, id_cliente ASC";

        var clientes = new List<Cliente>();

        await using NpgsqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion);
        while (await lector.ReadAsync(cancelacion))
        {
            clientes.Add(Leer(lector));
        }

        return clientes;
    }

    public async Task<Cliente?> ObtenerPorIdAsync(int idCliente, CancellationToken cancelacion)
    {
        await using NpgsqlConnection conexion = _fabrica.Crear();
        await conexion.OpenAsync(cancelacion);

        await using var comando = new NpgsqlCommand(
            $"SELECT {Columnas} FROM cliente WHERE id_cliente = @id", conexion);
        comando.Parameters.AddWithValue("id", idCliente);

        await using NpgsqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion);

        return await lector.ReadAsync(cancelacion) ? Leer(lector) : null;
    }

    public async Task<bool> ExisteCiAsync(
        int ci,
        string? extension,
        int? excluirIdCliente,
        CancellationToken cancelacion)
    {
        var sql = new StringBuilder(
            "SELECT EXISTS (SELECT 1 FROM cliente " +
            "WHERE ci = @ci AND extension IS NOT DISTINCT FROM @extension");

        if (excluirIdCliente.HasValue)
        {
            sql.Append(" AND id_cliente <> @excluir");
        }

        sql.Append(')');

        await using NpgsqlConnection conexion = _fabrica.Crear();
        await conexion.OpenAsync(cancelacion);

        await using var comando = new NpgsqlCommand(sql.ToString(), conexion);
        comando.Parameters.AddWithValue("ci", ci);
        comando.Parameters.AddWithValue(
            "extension",
            NpgsqlTypes.NpgsqlDbType.Varchar,
            (object?)extension ?? DBNull.Value);

        if (excluirIdCliente.HasValue)
        {
            comando.Parameters.AddWithValue("excluir", excluirIdCliente.Value);
        }

        return (bool)(await comando.ExecuteScalarAsync(cancelacion))!;
    }

    public async Task<int> InsertarAsync(Cliente cliente, int? idEmpleado, CancellationToken cancelacion)
    {
        const string sql = @"
            INSERT INTO cliente
                (ci, extension, nombre, apellido, correo, telefono, direccion,
                 activo, fecha_creacion, usuario_creacion)
            VALUES
                (@ci, @extension, @nombre, @apellido, @correo, @telefono, @direccion,
                 TRUE, NOW(), @usuario)
            RETURNING id_cliente";

        await using NpgsqlConnection conexion = _fabrica.Crear();
        await conexion.OpenAsync(cancelacion);

        await using var comando = new NpgsqlCommand(sql, conexion);
        AgregarDatos(comando, cliente);
        comando.Parameters.AddWithValue("usuario", (object?)idEmpleado ?? DBNull.Value);

        return Convert.ToInt32(await comando.ExecuteScalarAsync(cancelacion));
    }

    public async Task<bool> ActualizarAsync(Cliente cliente, int? idEmpleado, CancellationToken cancelacion)
    {
        const string sql = @"
            UPDATE cliente
               SET ci = @ci,
                   extension = @extension,
                   nombre = @nombre,
                   apellido = @apellido,
                   correo = @correo,
                   telefono = @telefono,
                   direccion = @direccion,
                   fecha_modificacion = NOW(),
                   usuario_modificacion = @usuario
             WHERE id_cliente = @id";

        await using NpgsqlConnection conexion = _fabrica.Crear();
        await conexion.OpenAsync(cancelacion);

        await using var comando = new NpgsqlCommand(sql, conexion);
        AgregarDatos(comando, cliente);
        comando.Parameters.AddWithValue("usuario", (object?)idEmpleado ?? DBNull.Value);
        comando.Parameters.AddWithValue("id", cliente.IdCliente);

        return await comando.ExecuteNonQueryAsync(cancelacion) > 0;
    }

    public Task<bool> DarDeBajaAsync(int idCliente, int? idEmpleado, CancellationToken cancelacion) =>
        CambiarEstadoAsync(idCliente, idEmpleado, nuevoEstado: false, cancelacion);

    public Task<bool> ReactivarAsync(int idCliente, int? idEmpleado, CancellationToken cancelacion) =>
        CambiarEstadoAsync(idCliente, idEmpleado, nuevoEstado: true, cancelacion);

    // ================== Producto genérico del Factory Method ==================

    /// <summary>
    /// Adaptador de <see cref="IGestionarRepository{T}"/>: delega en el
    /// listado con un filtro neutro y sin cancelación, según el contrato.
    /// </summary>
    public async Task<List<Cliente>> ObtenerTodosAsync() =>
        (await ListarAsync(
            new FiltroClientes(null, false, null, false),
            CancellationToken.None)).ToList();

    public Task<int> InsertarAsync(Cliente entidad) =>
        InsertarAsync(entidad, null, CancellationToken.None);

    public Task ActualizarAsync(Cliente entidad) =>
        ActualizarAsync(entidad, null, CancellationToken.None);

    /// <summary>Invierte el estado actual; el id de empleado se usa como auditoría.</summary>
    public async Task CambiarEstadoAsync(int id, int idEmpleadoResponsable)
    {
        Cliente? cliente = await ObtenerPorIdAsync(id, CancellationToken.None);
        if (cliente is null)
        {
            return;
        }

        if (cliente.Activo)
        {
            await DarDeBajaAsync(id, idEmpleadoResponsable, CancellationToken.None);
        }
        else
        {
            await ReactivarAsync(id, idEmpleadoResponsable, CancellationToken.None);
        }
    }

    public async Task<List<Cliente>> MostrarActivosAsync() =>
        (await ListarAsync(
            new FiltroClientes(null, true, null, false),
            CancellationToken.None)).ToList();

    private async Task<bool> CambiarEstadoAsync(
        int idCliente,
        int? idEmpleado,
        bool nuevoEstado,
        CancellationToken cancelacion)
    {
        // La baja lógica registra quién y cuándo; la reactivación limpia esos
        // campos para que el estado y la auditoría nunca se contradigan.
        string sql = nuevoEstado
            ? @"
            UPDATE cliente
               SET activo = @estado,
                   fecha_modificacion = NOW(),
                   usuario_modificacion = @usuario,
                   fecha_baja = NULL,
                   usuario_baja = NULL
             WHERE id_cliente = @id AND activo <> @estado"
            : @"
            UPDATE cliente
               SET activo = @estado,
                   fecha_modificacion = NOW(),
                   usuario_modificacion = @usuario,
                   fecha_baja = NOW(),
                   usuario_baja = @usuario
             WHERE id_cliente = @id AND activo <> @estado";

        await using NpgsqlConnection conexion = _fabrica.Crear();
        await conexion.OpenAsync(cancelacion);

        await using var comando = new NpgsqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("estado", nuevoEstado);
        comando.Parameters.AddWithValue("usuario", (object?)idEmpleado ?? DBNull.Value);
        comando.Parameters.AddWithValue("id", idCliente);

        return await comando.ExecuteNonQueryAsync(cancelacion) > 0;
    }

    private static void AgregarDatos(NpgsqlCommand comando, Cliente cliente)
    {
        comando.Parameters.AddWithValue("ci", (object?)cliente.Ci ?? DBNull.Value);
        comando.Parameters.AddWithValue("extension", (object?)cliente.Extension ?? DBNull.Value);
        comando.Parameters.AddWithValue("nombre", cliente.Nombre);
        comando.Parameters.AddWithValue("apellido", cliente.Apellido);
        comando.Parameters.AddWithValue("correo", (object?)cliente.Correo ?? DBNull.Value);
        comando.Parameters.AddWithValue("telefono", (object?)cliente.Telefono ?? DBNull.Value);
        comando.Parameters.AddWithValue("direccion", (object?)cliente.Direccion ?? DBNull.Value);
    }

    private static Cliente Leer(NpgsqlDataReader lector) => new()
    {
        IdCliente = lector.GetInt32(0),
        Ci = lector.IsDBNull(1) ? null : lector.GetInt32(1),
        Extension = lector.IsDBNull(2) ? null : lector.GetString(2),
        Nombre = lector.GetString(3),
        Apellido = lector.GetString(4),
        Correo = lector.IsDBNull(5) ? null : lector.GetString(5),
        Telefono = lector.IsDBNull(6) ? null : lector.GetString(6),
        Direccion = lector.IsDBNull(7) ? null : lector.GetString(7),
        Activo = lector.GetBoolean(8),
        FechaCreacion = lector.GetDateTime(9),
        UsuarioCreacion = lector.IsDBNull(10) ? null : lector.GetInt32(10),
        FechaModificacion = lector.IsDBNull(11) ? null : lector.GetDateTime(11),
        UsuarioModificacion = lector.IsDBNull(12) ? null : lector.GetInt32(12),
        FechaBaja = lector.IsDBNull(13) ? null : lector.GetDateTime(13),
        UsuarioBaja = lector.IsDBNull(14) ? null : lector.GetInt32(14)
    };

    private static string EscaparComodines(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
