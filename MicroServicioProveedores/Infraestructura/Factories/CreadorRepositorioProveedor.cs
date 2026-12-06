using MicroServicioProveedores.Dominio.Puertos;
using MicroServicioProveedores.Infraestructura.Persistencia;
using MongoDB.Driver;

namespace MicroServicioProveedores.Infraestructura.Factories;

/// <summary>
/// Creador concreto del Método de Fábrica. Hereda del creador abstracto de
/// Dominio y es el único lugar que referencia al repositorio Mongo.
/// </summary>
public sealed class CreadorRepositorioProveedor
    : CreadorRepositorioBase<IRepositorioProveedores>
{
    private readonly IMongoDatabase _database;

    public CreadorRepositorioProveedor(IMongoDatabase database)
    {
        _database = database;
    }

    /// <summary>Implementación concreta del método de fábrica.</summary>
    protected override IRepositorioProveedores MetodoFabrica()
        => new MongoProveedorRepositorio(_database);
}
