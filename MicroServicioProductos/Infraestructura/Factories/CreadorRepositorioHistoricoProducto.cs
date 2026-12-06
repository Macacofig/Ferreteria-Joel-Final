using MicroServicioProductos.Dominio.Puertos;
using MicroServicioProductos.Infraestructura.Conexion;
using MicroServicioProductos.Infraestructura.Repositorios;

namespace MicroServicioProductos.Infraestructura.Factories;

/// <summary>
/// Creador concreto del repositorio de histórico (tabla historico_producto).
/// </summary>
public sealed class CreadorRepositorioHistoricoProducto
    : CreadorRepositorio<IRepositoryHistoricoProducto>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioHistoricoProducto(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositoryHistoricoProducto CrearRepositorio() =>
        new MySqlHistoricoProductoRepository(_unidad);
}
