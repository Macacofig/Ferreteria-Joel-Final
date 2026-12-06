using MicroServicioClientes.Dominio.Puertos;
using MicroServicioClientes.Infraestructura.Conexion;
using MicroServicioClientes.Infraestructura.Repositorios;

namespace MicroServicioClientes.Infraestructura.Factories;

/// <summary>
/// Patrón Método de Fábrica (Creador Concreto): fabrica el repositorio de
/// contactos sobre PostgreSQL. Es el único lugar que conoce la clase concreta.
/// </summary>
public sealed class CreadorRepositorioContacto : CreadorRepositorio<IClienteContactoRepositorio>
{
    private readonly IFabricaConexion _fabricaConexion;

    public CreadorRepositorioContacto(IFabricaConexion fabricaConexion)
    {
        _fabricaConexion = fabricaConexion;
    }

    public override IClienteContactoRepositorio CrearRepositorio()
        => new PostgresClienteContactoRepositorio(_fabricaConexion);
}
