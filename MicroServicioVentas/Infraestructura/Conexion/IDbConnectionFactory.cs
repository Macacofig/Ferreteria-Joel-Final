using MySql.Data.MySqlClient;

namespace MicroServicioVentas.Infraestructura.Conexion;

/// <summary>Fábrica de conexiones MySQL del microservicio de ventas.</summary>
public interface IDbConnectionFactory
{
    MySqlConnection CreateConnection();
}
