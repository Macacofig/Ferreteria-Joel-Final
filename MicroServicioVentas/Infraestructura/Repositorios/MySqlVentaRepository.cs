using MicroServicioVentas.Dominio.Entidades;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Aplicacion.Utilidades;
using MicroServicioVentas.Infraestructura.Conexion;
using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Repositorios;

/// <summary>
/// Persistencia de la venta y su detalle en <c>bdventas</c>. Todas las
/// sentencias son parametrizadas y se inscriben en la transacción activa de la
/// unidad de trabajo.
/// </summary>
public sealed class MySqlVentaRepository : IRepositorioVenta
{
    private readonly IMySqlUnitOfWork _unidad;

    public MySqlVentaRepository(IMySqlUnitOfWork unidad)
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

    public async Task<IReadOnlyList<VentaProductoResumen>> ResumirPorProductoAsync(
        int cantidadMinima, string metodoPago, CancellationToken ct = default)
    {
        // Filtra cada detalle antes de agrupar. Prorratea descuentos de cabecera
        // para que el importe refleje lo efectivamente cobrado, no el subtotal.
        const string sql = """
            SELECT d.CodigoProducto AS Codigo, MAX(d.NombreProducto) AS Producto,
                   SUM(d.Cantidad) AS CantidadTotal,
                   ROUND(SUM(d.TotalProducto * v.MontoTotal / NULLIF(v.MontoSubtotal, 0)), 2) AS TotalRecaudado
            FROM venta v
            INNER JOIN detalle_venta d ON d.IdVenta = v.IdVenta
            WHERE v.EstadoVenta = 'Registrada' AND v.outbox_estado = 'Completado'
              AND v.EstadoPago = 'Pagado' AND v.MetodoPago = @metodo
              AND d.Cantidad > @cantidad
            GROUP BY d.CodigoProducto
            ORDER BY TotalRecaudado DESC, Codigo ASC
            """;
        using var command = CrearComando(sql);
        command.Parameters.AddWithValue("@metodo", metodoPago);
        command.Parameters.AddWithValue("@cantidad", cantidadMinima);
        using var reader = await command.ExecuteReaderAsync(ct);
        var filas = new List<VentaProductoResumen>();
        while (await reader.ReadAsync(ct))
            filas.Add(new VentaProductoResumen(
                reader.GetString(0), reader.GetString(1), Convert.ToInt32(reader.GetValue(2)),
                reader.IsDBNull(3) ? 0 : reader.GetDecimal(3)));
        return filas;
    }

    public async Task<int> InsertarAsync(
        Venta venta,
        IReadOnlyList<DetalleVenta> detalles,
        CancellationToken ct = default)
    {
        const string query = @"
            INSERT INTO venta
            (
                CodigoVenta, EstadoVenta, IdCliente, NombreCliente, CiCliente,
                MetodoPago, EstadoPago, MontoSubtotal, MontoDescuento,
                DescuentoDetalle, MontoTotal, FechaRegistro, FechaActualizacion,
                UsuarioCreacion, NombreEmpleadoResponsable, outbox_estado
            )
            VALUES
            (
                @codigoVenta, @estadoVenta, @idCliente, @nombreCliente, @ciCliente,
                @metodoPago, @estadoPago, @montoSubtotal, @montoDescuento,
                @descuentoDetalle, @montoTotal, @fechaRegistro, @fechaActualizacion,
                @usuarioCreacion, @nombreEmpleadoResponsable, @outboxEstado
            )";

        using MySqlCommand command = CrearComando(query);

        command.Parameters.AddWithValue(
            "@codigoVenta", (object?)venta.CodigoVenta ?? DBNull.Value);
        command.Parameters.AddWithValue("@estadoVenta", venta.EstadoVenta);
        command.Parameters.AddWithValue("@idCliente", venta.IdCliente);
        command.Parameters.AddWithValue("@nombreCliente", venta.NombreCliente);
        command.Parameters.AddWithValue("@ciCliente", venta.CiCliente);
        command.Parameters.AddWithValue("@metodoPago", venta.MetodoPago);
        command.Parameters.AddWithValue("@estadoPago", venta.EstadoPago);
        command.Parameters.AddWithValue("@montoSubtotal", venta.MontoSubtotal);
        command.Parameters.AddWithValue("@montoDescuento", venta.MontoDescuento);
        command.Parameters.AddWithValue(
            "@descuentoDetalle", (object?)venta.DescuentoDetalle ?? DBNull.Value);
        command.Parameters.AddWithValue("@montoTotal", venta.MontoTotal);
        command.Parameters.AddWithValue("@fechaRegistro", venta.FechaRegistro);
        command.Parameters.AddWithValue(
            "@fechaActualizacion", (object?)venta.FechaActualizacion ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "@usuarioCreacion", (object?)venta.UsuarioCreacion ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "@nombreEmpleadoResponsable", venta.NombreEmpleadoResponsable);
        command.Parameters.AddWithValue("@outboxEstado", venta.OutboxEstado);

        await command.ExecuteNonQueryAsync(ct);

        int idVenta = Convert.ToInt32(command.LastInsertedId);
        venta.IdVenta = idVenta;

        foreach (DetalleVenta detalle in detalles)
        {
            detalle.IdVenta = idVenta;
            await InsertarDetalleAsync(detalle, ct);
        }

        return idVenta;
    }

    private async Task InsertarDetalleAsync(
        DetalleVenta detalle,
        CancellationToken ct)
    {
        const string query = @"
            INSERT INTO detalle_venta
            (
                IdVenta, IdProducto, NombreProducto, CodigoProducto,
                UnidadMedida, Cantidad, PrecioUnitario, TotalProducto,
                FechaRegistro, IdEmpleadoResponsable
            )
            VALUES
            (
                @idVenta, @idProducto, @nombreProducto, @codigoProducto,
                @unidadMedida, @cantidad, @precioUnitario, @totalProducto,
                @fechaRegistro, @idEmpleadoResponsable
            )";

        using MySqlCommand command = CrearComando(query);

        command.Parameters.AddWithValue("@idVenta", detalle.IdVenta);
        command.Parameters.AddWithValue("@idProducto", detalle.IdProducto);
        command.Parameters.AddWithValue("@nombreProducto", detalle.NombreProducto);
        command.Parameters.AddWithValue("@codigoProducto", detalle.CodigoProducto);
        command.Parameters.AddWithValue("@unidadMedida", detalle.UnidadMedida);
        command.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
        command.Parameters.AddWithValue("@precioUnitario", detalle.PrecioUnitario);
        command.Parameters.AddWithValue("@totalProducto", detalle.TotalProducto);
        command.Parameters.AddWithValue("@fechaRegistro", detalle.FechaRegistro);
        command.Parameters.AddWithValue(
            "@idEmpleadoResponsable", detalle.IdEmpleadoResponsable);

        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task AsignarCodigoAsync(
        int idVenta,
        string codigo,
        CancellationToken ct = default)
    {
        const string query =
            "UPDATE venta SET CodigoVenta = @codigo WHERE IdVenta = @id";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@codigo", codigo);
        command.Parameters.AddWithValue("@id", idVenta);

        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<Venta?> ObtenerPorIdAsync(
        int idVenta,
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT IdVenta, CodigoVenta, EstadoVenta, IdCliente, NombreCliente,
                   CiCliente, MetodoPago, EstadoPago, MontoSubtotal,
                   MontoDescuento, DescuentoDetalle, MontoTotal, FechaRegistro,
                   FechaActualizacion, FechaAnulacion, MotivoAnulacion,
                   IdEmpleadoAnulacion, NombreEmpleadoAnulacion,
                   UsuarioCreacion, UsuarioModificacion, UsuarioBaja, FechaBaja,
                   NombreEmpleadoResponsable, outbox_estado
            FROM venta
            WHERE IdVenta = @id
            LIMIT 1";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", idVenta);

        using MySqlDataReader reader =
            (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        return await reader.ReadAsync(ct) ? MapearVenta(reader) : null;
    }

    public async Task<IReadOnlyList<Venta>> ListarAsync(
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT IdVenta, CodigoVenta, EstadoVenta, IdCliente, NombreCliente,
                   CiCliente, MetodoPago, EstadoPago, MontoSubtotal,
                   MontoDescuento, DescuentoDetalle, MontoTotal, FechaRegistro,
                   FechaActualizacion, FechaAnulacion, MotivoAnulacion,
                   IdEmpleadoAnulacion, NombreEmpleadoAnulacion,
                   UsuarioCreacion, UsuarioModificacion, UsuarioBaja, FechaBaja,
                   NombreEmpleadoResponsable, outbox_estado
            FROM venta
            ORDER BY FechaRegistro DESC, IdVenta DESC";

        using MySqlCommand command = CrearComando(query);

        using MySqlDataReader reader =
            (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        List<Venta> ventas = new();

        while (await reader.ReadAsync(ct))
        {
            ventas.Add(MapearVenta(reader));
        }

        return ventas;
    }

    public async Task<IReadOnlyList<DetalleVenta>> ObtenerDetallesAsync(
        int idVenta,
        CancellationToken ct = default)
    {
        const string query = @"
            SELECT IdDetalleVenta, IdVenta, IdProducto, NombreProducto,
                   CodigoProducto, UnidadMedida, Cantidad, PrecioUnitario,
                   TotalProducto, FechaRegistro, IdEmpleadoResponsable
            FROM detalle_venta
            WHERE IdVenta = @id
            ORDER BY IdDetalleVenta ASC";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", idVenta);

        using MySqlDataReader reader =
            (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        List<DetalleVenta> detalles = new();

        while (await reader.ReadAsync(ct))
        {
            detalles.Add(MapearDetalle(reader));
        }

        return detalles;
    }

    public async Task<bool> MarcarCompletadaAsync(
        int idVenta,
        DateTime fecha,
        CancellationToken ct = default)
    {
        const string query = @"
            UPDATE venta
            SET outbox_estado = 'Completado',
                FechaActualizacion = @fecha
            WHERE IdVenta = @id";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", idVenta);
        command.Parameters.AddWithValue("@fecha", fecha);

        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> MarcarAnuladaAsync(
        int idVenta,
        string motivo,
        int? idEmpleadoAnulacion,
        string? nombreEmpleadoAnulacion,
        DateTime fecha,
        CancellationToken ct = default)
    {
        const string query = @"
            UPDATE venta
            SET EstadoVenta = 'Anulada',
                EstadoPago = 'Anulado',
                MontoTotal = 0.00,
                MotivoAnulacion = @motivo,
                IdEmpleadoAnulacion = @idEmpleado,
                NombreEmpleadoAnulacion = @nombreEmpleado,
                FechaAnulacion = @fecha,
                FechaActualizacion = @fecha,
                UsuarioModificacion = @idEmpleado,
                UsuarioBaja = @idEmpleado,
                FechaBaja = @fecha,
                outbox_estado = 'Completado'
            WHERE IdVenta = @id
              AND EstadoVenta = 'Registrada'";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", idVenta);
        command.Parameters.AddWithValue("@motivo", motivo);
        command.Parameters.AddWithValue(
            "@idEmpleado", (object?)idEmpleadoAnulacion ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "@nombreEmpleado",
            (object?)nombreEmpleadoAnulacion ?? DBNull.Value);
        command.Parameters.AddWithValue("@fecha", fecha);

        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> OutboxEstadoAsync(
        int idVenta,
        string estado,
        CancellationToken ct = default)
    {
        const string query = @"
            UPDATE venta
            SET outbox_estado = @estado,
                FechaActualizacion = @fecha
            WHERE IdVenta = @id";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", idVenta);
        command.Parameters.AddWithValue("@estado", estado);
        command.Parameters.AddWithValue("@fecha", FechaBolivia.Ahora());

        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    private static Venta MapearVenta(MySqlDataReader reader) => new()
    {
        IdVenta = Convert.ToInt32(reader["IdVenta"]),
        CodigoVenta = TextoNulo(reader, "CodigoVenta"),
        EstadoVenta = Texto(reader, "EstadoVenta"),
        IdCliente = Convert.ToInt32(reader["IdCliente"]),
        NombreCliente = Texto(reader, "NombreCliente"),
        CiCliente = Texto(reader, "CiCliente"),
        MetodoPago = Texto(reader, "MetodoPago"),
        EstadoPago = Texto(reader, "EstadoPago"),
        MontoSubtotal = Convert.ToDecimal(reader["MontoSubtotal"]),
        MontoDescuento = Convert.ToDecimal(reader["MontoDescuento"]),
        DescuentoDetalle = TextoNulo(reader, "DescuentoDetalle"),
        MontoTotal = Convert.ToDecimal(reader["MontoTotal"]),
        FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"]),
        FechaActualizacion = FechaNula(reader, "FechaActualizacion"),
        FechaAnulacion = FechaNula(reader, "FechaAnulacion"),
        MotivoAnulacion = TextoNulo(reader, "MotivoAnulacion"),
        IdEmpleadoAnulacion = EnteroNulo(reader, "IdEmpleadoAnulacion"),
        NombreEmpleadoAnulacion = TextoNulo(reader, "NombreEmpleadoAnulacion"),
        UsuarioCreacion = EnteroNulo(reader, "UsuarioCreacion"),
        UsuarioModificacion = EnteroNulo(reader, "UsuarioModificacion"),
        UsuarioBaja = EnteroNulo(reader, "UsuarioBaja"),
        FechaBaja = FechaNula(reader, "FechaBaja"),
        NombreEmpleadoResponsable = Texto(reader, "NombreEmpleadoResponsable"),
        OutboxEstado = Texto(reader, "outbox_estado")
    };

    private static DetalleVenta MapearDetalle(MySqlDataReader reader) => new()
    {
        IdDetalleVenta = Convert.ToInt32(reader["IdDetalleVenta"]),
        IdVenta = Convert.ToInt32(reader["IdVenta"]),
        IdProducto = Convert.ToInt32(reader["IdProducto"]),
        NombreProducto = Texto(reader, "NombreProducto"),
        CodigoProducto = Texto(reader, "CodigoProducto"),
        UnidadMedida = Texto(reader, "UnidadMedida"),
        Cantidad = Convert.ToInt32(reader["Cantidad"]),
        PrecioUnitario = Convert.ToDecimal(reader["PrecioUnitario"]),
        TotalProducto = Convert.ToDecimal(reader["TotalProducto"]),
        FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"]),
        IdEmpleadoResponsable = Convert.ToInt32(reader["IdEmpleadoResponsable"])
    };

    private static string Texto(MySqlDataReader reader, string nombre) =>
        reader[nombre] as string ?? string.Empty;

    private static string? TextoNulo(MySqlDataReader reader, string nombre) =>
        reader[nombre] is DBNull ? null : reader[nombre] as string;

    private static DateTime? FechaNula(MySqlDataReader reader, string nombre) =>
        reader[nombre] is DateTime fecha ? fecha : null;

    private static int? EnteroNulo(MySqlDataReader reader, string nombre) =>
        reader[nombre] is DBNull ? null : Convert.ToInt32(reader[nombre]);
}
