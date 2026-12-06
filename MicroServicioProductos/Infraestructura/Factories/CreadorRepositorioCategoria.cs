using MicroServicioProductos.Dominio.Puertos;
using MicroServicioProductos.Infraestructura.Conexion;
using MicroServicioProductos.Infraestructura.Repositorios;

namespace MicroServicioProductos.Infraestructura.Factories;

/// <summary>Creador concreto del repositorio de categorías (tabla categoria).</summary>
public sealed class CreadorRepositorioCategoria
    : CreadorRepositorio<IRepositoryCategoria>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioCategoria(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositoryCategoria CrearRepositorio() =>
        new MySqlCategoriaRepository(_unidad);
}
