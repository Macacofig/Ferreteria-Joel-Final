using FERRETERIA__Joel.Dominio.Puertos;
using FERRETERIA__Joel.Infraestructura.Conexion;
using FERRETERIA__Joel.Infraestructura.Repositorios;

namespace FERRETERIA__Joel.Infraestructura.Factories
{
    public class CreadorRepositorioBitacora : CreadorRepositorio<IRepositoryBitacora>
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public CreadorRepositorioBitacora(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public override IRepositoryBitacora CrearRepositorio()
        {
            return new MySqlBitacoraRepository(_connectionFactory);
        }
    }
}
