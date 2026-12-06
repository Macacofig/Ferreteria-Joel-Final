using FERRETERIA__Joel.Dominio.Puertos;
using FERRETERIA__Joel.Infraestructura.Conexion;
using FERRETERIA__Joel.Infraestructura.Repositorios;

namespace FERRETERIA__Joel.Infraestructura.Factories
{
    public class CreadorRepositorioEmpleado : CreadorRepositorio<IRepositoryEmpleado>
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public CreadorRepositorioEmpleado(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public override IRepositoryEmpleado CrearRepositorio()
        {
            return new MySqlEmpleadoRepository(_connectionFactory);
        }
    }
}
