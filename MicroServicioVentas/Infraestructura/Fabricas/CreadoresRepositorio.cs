using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Infraestructura.Conexion;
using MicroServicioVentas.Infraestructura.Repositorios;

namespace MicroServicioVentas.Infraestructura.Fabricas;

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
