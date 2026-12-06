using MicroServicioProductos.Dominio.Puertos;
using MicroServicioProductos.Infraestructura.Conexion;
using MicroServicioProductos.Infraestructura.Repositorios;

namespace MicroServicioProductos.Infraestructura.Factories;

/// <summary>Creador concreto del repositorio de marcas (tabla marca).</summary>
public sealed class CreadorRepositorioMarca : CreadorRepositorio<IRepositoryMarca>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioMarca(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositoryMarca CrearRepositorio() =>
        new MySqlMarcaRepository(_unidad);
}
