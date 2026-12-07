using MicroServicioReportes.Dominio.Entidades;
using MicroServicioReportes.Dominio.Puertos;
using MicroServicioReportes.Infraestructura.Conexion;
using MySql.Data.MySqlClient;

namespace MicroServicioReportes.Infraestructura.Repositorios;

/// <summary>
/// Persistencia de las facturas en <c>bdreportes</c> (MySQL, ADO.NET).
/// La cabecera y el detalle se guardan en una sola transacción.
/// </summary>
public sealed class MySqlFacturaRepository : IFacturaRepository
{
    private readonly IMySqlUnitOfWork _unidad;

    public MySqlFacturaRepository(IMySqlUnitOfWork unidad)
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

    public async Task<int> GuardarAsync(Factura factura, CancellationToken ct = default)
    {
        bool propia = _unidad.Transaction is null;

        if (propia)
        {
            await _unidad.IniciarAsync(ct);
        }

        try
        {
            const string query = @"
                INSERT INTO factura
                (
                    IdVenta, CodigoVenta, FechaGeneracion, UsuarioGeneracion,
                    NombreCliente, CiCliente, NombreEmpleadoResponsable,
                    NombreEmpleadoAnulacion, Subtotal, Descuento,
                    DescuentoDetalle, Total, MetodoPago, EstadoPago
                )
                VALUES
                (
                    @idVenta, @codigoVenta, @fechaGeneracion, @usuarioGeneracion,
                    @nombreCliente, @ciCliente, @nombreEmpleadoResponsable,
                    @nombreEmpleadoAnulacion, @subtotal, @descuento,
                    @descuentoDetalle, @total, @metodoPago, @estadoPago
                )";

            using MySqlCommand command = CrearComando(query);

            command.Parameters.AddWithValue("@idVenta", factura.IdVenta);
            command.Parameters.AddWithValue("@codigoVenta", factura.CodigoVenta);
            command.Parameters.AddWithValue("@fechaGeneracion", factura.FechaGeneracion);
            command.Parameters.AddWithValue("@usuarioGeneracion", factura.UsuarioGeneracion);
            command.Parameters.AddWithValue("@nombreCliente", factura.NombreCliente);
            command.Parameters.AddWithValue("@ciCliente", factura.CiCliente);
            command.Parameters.AddWithValue("@nombreEmpleadoResponsable", factura.NombreEmpleadoResponsable);
            command.Parameters.AddWithValue("@nombreEmpleadoAnulacion", (object?)factura.NombreEmpleadoAnulacion ?? DBNull.Value);
            command.Parameters.AddWithValue("@subtotal", factura.Subtotal);
            command.Parameters.AddWithValue("@descuento", factura.Descuento);
            command.Parameters.AddWithValue("@descuentoDetalle", (object?)factura.DescuentoDetalle ?? DBNull.Value);
            command.Parameters.AddWithValue("@total", factura.Total);
            command.Parameters.AddWithValue("@metodoPago", factura.MetodoPago);
            command.Parameters.AddWithValue("@estadoPago", factura.EstadoPago);

            await command.ExecuteNonQueryAsync(ct);
            int idFactura = Convert.ToInt32(command.LastInsertedId);
            factura.IdFactura = idFactura;

            foreach (LineaFactura linea in factura.Lineas)
            {
                await InsertarLineaAsync(idFactura, linea, ct);
            }

            if (propia)
            {
                await _unidad.ConfirmarAsync(ct);
            }

            return idFactura;
        }
        catch
        {
            if (propia)
            {
                await _unidad.RevertirAsync();
            }

            throw;
        }
    }

    private async Task InsertarLineaAsync(int idFactura, LineaFactura linea, CancellationToken ct)
    {
        const string query = @"
            INSERT INTO factura_detalle
            (
                IdFactura, IdProducto, NombreProducto, CodigoProducto,
                Unidad, Cantidad, PrecioUnitario, Total
            )
            VALUES
            (
                @idFactura, @idProducto, @nombreProducto, @codigoProducto,
                @unidad, @cantidad, @precioUnitario, @total
            )";

        using MySqlCommand command = CrearComando(query);

        command.Parameters.AddWithValue("@idFactura", idFactura);
        command.Parameters.AddWithValue("@idProducto", linea.IdProducto);
        command.Parameters.AddWithValue("@nombreProducto", linea.NombreProducto);
        command.Parameters.AddWithValue("@codigoProducto", linea.CodigoProducto);
        command.Parameters.AddWithValue("@unidad", linea.Unidad);
        command.Parameters.AddWithValue("@cantidad", linea.Cantidad);
        command.Parameters.AddWithValue("@precioUnitario", linea.PrecioUnitario);
        command.Parameters.AddWithValue("@total", linea.Total);

        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<Factura?> ObtenerPorIdVentaAsync(int idVenta, CancellationToken ct = default)
    {
        const string query = @"
            SELECT f.IdFactura, f.IdVenta, f.CodigoVenta, f.FechaGeneracion,
                   f.UsuarioGeneracion, f.NombreCliente, f.CiCliente,
                   f.NombreEmpleadoResponsable, f.NombreEmpleadoAnulacion,
                   f.Subtotal, f.Descuento, f.DescuentoDetalle, f.Total,
                   f.MetodoPago, f.EstadoPago,
                   d.IdProducto, d.NombreProducto, d.CodigoProducto,
                   d.Unidad, d.Cantidad, d.PrecioUnitario, d.Total AS TotalDetalle
            FROM factura f
            LEFT JOIN factura_detalle d ON f.IdFactura = d.IdFactura
            WHERE f.IdVenta = @idVenta
            ORDER BY d.IdDetalleFactura ASC";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@idVenta", idVenta);

        using MySqlDataReader reader = (MySqlDataReader)await command.ExecuteReaderAsync(ct);

        Factura? factura = null;

        while (await reader.ReadAsync(ct))
        {
            if (factura is null)
            {
                factura = new Factura
                {
                    IdFactura = Convert.ToInt32(reader["IdFactura"]),
                    IdVenta = Convert.ToInt32(reader["IdVenta"]),
                    CodigoVenta = reader["CodigoVenta"] as string ?? string.Empty,
                    FechaGeneracion = Convert.ToDateTime(reader["FechaGeneracion"]),
                    UsuarioGeneracion = reader["UsuarioGeneracion"] as string ?? string.Empty,
                    NombreCliente = reader["NombreCliente"] as string ?? string.Empty,
                    CiCliente = reader["CiCliente"] as string ?? string.Empty,
                    NombreEmpleadoResponsable = reader["NombreEmpleadoResponsable"] as string ?? string.Empty,
                    NombreEmpleadoAnulacion = reader["NombreEmpleadoAnulacion"] as string,
                    Subtotal = Convert.ToDecimal(reader["Subtotal"]),
                    Descuento = Convert.ToDecimal(reader["Descuento"]),
                    DescuentoDetalle = reader["DescuentoDetalle"] as string,
                    Total = Convert.ToDecimal(reader["Total"]),
                    MetodoPago = reader["MetodoPago"] as string ?? string.Empty,
                    EstadoPago = reader["EstadoPago"] as string ?? string.Empty
                };
            }

            if (reader["IdProducto"] is not DBNull)
            {
                factura.Lineas.Add(new LineaFactura
                {
                    IdProducto = Convert.ToInt32(reader["IdProducto"]),
                    NombreProducto = reader["NombreProducto"] as string ?? string.Empty,
                    CodigoProducto = reader["CodigoProducto"] as string ?? string.Empty,
                    Unidad = reader["Unidad"] as string ?? string.Empty,
                    Cantidad = Convert.ToInt32(reader["Cantidad"]),
                    PrecioUnitario = Convert.ToDecimal(reader["PrecioUnitario"]),
                    Total = Convert.ToDecimal(reader["TotalDetalle"])
                });
            }
        }

        return factura;
    }

    public async Task<bool> ExisteVenta(int idVenta, CancellationToken ct = default)
    {
        const string query = "SELECT COUNT(1) FROM factura WHERE IdVenta = @id";

        using MySqlCommand command = CrearComando(query);
        command.Parameters.AddWithValue("@id", idVenta);

        object? resultado = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt64(resultado) > 0;
    }

    public async Task<int> GuardarOActualizarAsync(Factura factura, CancellationToken ct = default)
    {
        bool propia = _unidad.Transaction is null;
        if (propia) await _unidad.IniciarAsync(ct);

        try
        {
            const string existeSql = "SELECT IdFactura FROM factura WHERE IdVenta = @idVenta LIMIT 1";
            int idFactura = 0;
            using (MySqlCommand cmdExiste = CrearComando(existeSql))
            {
                cmdExiste.Parameters.AddWithValue("@idVenta", factura.IdVenta);
                object? existente = await cmdExiste.ExecuteScalarAsync(ct);
                if (existente is not null && existente is not DBNull)
                    idFactura = Convert.ToInt32(existente);
            }

            if (idFactura <= 0)
            {
                if (propia) await _unidad.RevertirAsync();
                return await GuardarAsync(factura, ct);
            }

            const string update = @"
                UPDATE factura
                SET CodigoVenta = @codigoVenta,
                    UsuarioGeneracion = @usuarioGeneracion,
                    NombreCliente = @nombreCliente,
                    CiCliente = @ciCliente,
                    NombreEmpleadoResponsable = @nombreEmpleadoResponsable,
                    NombreEmpleadoAnulacion = @nombreEmpleadoAnulacion,
                    Subtotal = @subtotal,
                    Descuento = @descuento,
                    DescuentoDetalle = @descuentoDetalle,
                    Total = @total,
                    MetodoPago = @metodoPago,
                    EstadoPago = @estadoPago
                WHERE IdFactura = @idFactura";

            using (MySqlCommand command = CrearComando(update))
            {
                command.Parameters.AddWithValue("@idFactura", idFactura);
                command.Parameters.AddWithValue("@codigoVenta", factura.CodigoVenta);
                command.Parameters.AddWithValue("@usuarioGeneracion", factura.UsuarioGeneracion);
                command.Parameters.AddWithValue("@nombreCliente", factura.NombreCliente);
                command.Parameters.AddWithValue("@ciCliente", factura.CiCliente);
                command.Parameters.AddWithValue("@nombreEmpleadoResponsable", factura.NombreEmpleadoResponsable);
                command.Parameters.AddWithValue("@nombreEmpleadoAnulacion", (object?)factura.NombreEmpleadoAnulacion ?? DBNull.Value);
                command.Parameters.AddWithValue("@subtotal", factura.Subtotal);
                command.Parameters.AddWithValue("@descuento", factura.Descuento);
                command.Parameters.AddWithValue("@descuentoDetalle", (object?)factura.DescuentoDetalle ?? DBNull.Value);
                command.Parameters.AddWithValue("@total", factura.Total);
                command.Parameters.AddWithValue("@metodoPago", factura.MetodoPago);
                command.Parameters.AddWithValue("@estadoPago", factura.EstadoPago);
                await command.ExecuteNonQueryAsync(ct);
            }

            using (MySqlCommand del = CrearComando("DELETE FROM factura_detalle WHERE IdFactura = @idFactura"))
            {
                del.Parameters.AddWithValue("@idFactura", idFactura);
                await del.ExecuteNonQueryAsync(ct);
            }

            foreach (LineaFactura linea in factura.Lineas)
            {
                await InsertarLineaAsync(idFactura, linea, ct);
            }

            factura.IdFactura = idFactura;
            if (propia) await _unidad.ConfirmarAsync(ct);
            return idFactura;
        }
        catch
        {
            if (propia) await _unidad.RevertirAsync();
            throw;
        }
    }
}