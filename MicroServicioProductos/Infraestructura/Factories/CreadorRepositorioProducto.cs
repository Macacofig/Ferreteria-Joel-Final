using MicroServicioProductos.Dominio.Puertos;
using MicroServicioProductos.Infraestructura.Conexion;
using MicroServicioProductos.Infraestructura.Repositorios;

namespace MicroServicioProductos.Infraestructura.Factories;

/// <summary>Creador concreto del repositorio de productos (tabla producto).</summary>
public sealed class CreadorRepositorioProducto
    : CreadorRepositorio<IRepositoryProducto>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioProducto(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositoryProducto CrearRepositorio() =>
        new MySqlProductoRepository(_unidad);
}
