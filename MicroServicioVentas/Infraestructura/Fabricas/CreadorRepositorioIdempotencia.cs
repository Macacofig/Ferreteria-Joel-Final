using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Conexion;
using MicroServicioVentas.Infraestructura.Repositorios;

namespace MicroServicioVentas.Infraestructura.Fabricas;

/// <summary>Creador concreto (Factory Method) del repositorio de idempotencia.</summary>
public sealed class CreadorRepositorioIdempotencia
    : CreadorRepositorio<IRepositorioIdempotencia>
{
    private readonly IMySqlUnitOfWork _unidad;

    public CreadorRepositorioIdempotencia(IMySqlUnitOfWork unidad)
    {
        _unidad = unidad;
    }

    public override IRepositorioIdempotencia CrearRepositorio() =>
        new MySqlIdempotenciaRepository(_unidad);
}
