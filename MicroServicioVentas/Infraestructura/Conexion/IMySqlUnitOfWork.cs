using MicroServicioVentas.Dominio.Puertos;
using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Conexion;

/// <summary>
/// Extensión MySQL de <see cref="IUnidadDeTrabajo"/>. Los repositorios leen la
/// conexión y la transacción activas para que venta, detalle, saga y Outbox se
/// confirmen en un único commit local.
/// </summary>
public interface IMySqlUnitOfWork : IUnidadDeTrabajo
{
    MySqlConnection Connection { get; }

    MySqlTransaction? Transaction { get; }
}
