using MySql.Data.MySqlClient;

namespace MicroServicioReportes.Infraestructura.Conexion;

/// <summary>
/// Unidad de trabajo MySQL: expone la conexión y la transacción activas para
/// que el repositorio de facturas participe en un único commit local.
/// </summary>
public interface IMySqlUnitOfWork : IAsyncDisposable
{
    MySqlConnection Connection { get; }

    MySqlTransaction? Transaction { get; }

    Task IniciarAsync(CancellationToken ct = default);

    Task ConfirmarAsync(CancellationToken ct = default);

    Task RevertirAsync();
}
