using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Conexion;
using MicroServicioVentas.Infraestructura.Repositorios;

namespace MicroServicioVentas.Infraestructura.Fabricas;

/// <summary>Creador concreto (Factory Method) del repositorio outbox.</summary>
public sealed class CreadorRepositorioOutbox
    : CreadorRepositorio<IRepositorioOutbox>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioOutbox(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositorioOutbox CrearRepositorio() =>
        new MySqlOutboxRepository(_unidad);
}
