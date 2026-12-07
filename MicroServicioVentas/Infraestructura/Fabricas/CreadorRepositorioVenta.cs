using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Conexion;
using MicroServicioVentas.Infraestructura.Repositorios;

namespace MicroServicioVentas.Infraestructura.Fabricas;

/// <summary>Creador concreto (Factory Method) del repositorio de ventas.</summary>
public sealed class CreadorRepositorioVenta
    : CreadorRepositorio<IRepositorioVenta>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioVenta(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositorioVenta CrearRepositorio() =>
        new MySqlVentaRepository(_unidad);
}
