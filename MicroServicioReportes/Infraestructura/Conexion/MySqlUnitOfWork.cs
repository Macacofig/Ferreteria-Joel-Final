using System.Data;
using MySql.Data.MySqlClient;

namespace MicroServicioReportes.Infraestructura.Conexion;

/// <summary>
/// Unidad de trabajo con una sola conexión por petición (scoped). La factura y
/// su detalle comparten la misma transacción.
/// </summary>
public sealed class MySqlUnitOfWork : IMySqlUnitOfWork
{
    private readonly IDbConnectionFactory _connectionFactory;
    private MySqlConnection? _connection;
    private MySqlTransaction? _transaction;

    public MySqlUnitOfWork(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public MySqlConnection Connection
    {
        get
        {
            _connection ??= _connectionFactory.CreateConnection();

            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }

            return _connection;
        }
    }

    public MySqlTransaction? Transaction => _transaction;

    public async Task IniciarAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
        {
            return;
        }

        _transaction = await Connection.BeginTransactionAsync(ct);
    }

    public async Task ConfirmarAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.CommitAsync(ct);
        _transaction.Dispose();
        _transaction = null;
    }

    public async Task RevertirAsync()
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.RollbackAsync(CancellationToken.None);
        _transaction.Dispose();
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await RevertirAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
