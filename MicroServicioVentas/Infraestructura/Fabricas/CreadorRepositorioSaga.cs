using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Conexion;
using MicroServicioVentas.Infraestructura.Repositorios;

namespace MicroServicioVentas.Infraestructura.Fabricas;

/// <summary>Creador concreto (Factory Method) del repositorio de sagas.</summary>
public sealed class CreadorRepositorioSaga
    : CreadorRepositorio<IRepositorioSaga>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioSaga(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositorioSaga CrearRepositorio() =>
        new MySqlSagaRepository(_unidad);
}
