using MicroServicioClientes.Dominio.Puertos;
using MicroServicioClientes.Infraestructura.Conexion;
using MicroServicioClientes.Infraestructura.Repositorios;

namespace MicroServicioClientes.Infraestructura.Factories;

/// <summary>
/// Patrón Método de Fábrica (Creador Concreto): fabrica el repositorio de
/// clientes sobre PostgreSQL.
/// </summary>
public sealed class CreadorRepositorioCliente : CreadorRepositorio<IClienteRepositorio>
{
    private readonly IFabricaConexion _fabricaConexion;

    public CreadorRepositorioCliente(IFabricaConexion fabricaConexion)
    {
        _fabricaConexion = fabricaConexion;
    }

    public override IClienteRepositorio CrearRepositorio() =>
        new PostgresClienteRepositorio(_fabricaConexion);
}
