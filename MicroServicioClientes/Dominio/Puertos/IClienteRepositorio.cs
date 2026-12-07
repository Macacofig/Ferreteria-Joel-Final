using MicroServicioClientes.Dominio.Entidades;

namespace MicroServicioClientes.Dominio.Puertos;

/// <summary>
/// Puerto de salida: persistencia de clientes. El dominio no conoce PostgreSQL.
/// El producto del Factory Method es <see cref="IGestionarRepository{T}"/>,
/// especializado aquí para <see cref="Cliente"/> con operaciones propias.
/// </summary>
public interface IClienteRepositorio : IGestionarRepository<Cliente>
{
    Task<IReadOnlyList<Cliente>> ListarAsync(FiltroClientes filtro, CancellationToken cancelacion);

    Task<Cliente?> ObtenerPorIdAsync(int idCliente, CancellationToken cancelacion);

    /// <summary>
    /// Indica si ya existe la combinación CI + extensión, ignorando
    /// opcionalmente un cliente (edición). La extensión puede ser nula.
    /// </summary>
    Task<bool> ExisteCiAsync(
        int ci,
        string? extension,
        int? excluirIdCliente,
        CancellationToken cancelacion);

    /// <summary>Inserta y devuelve el identificador generado.</summary>
    Task<int> InsertarAsync(Cliente cliente, int? idEmpleado, CancellationToken cancelacion);

    Task<bool> ActualizarAsync(Cliente cliente, int? idEmpleado, CancellationToken cancelacion);

    /// <summary>Baja lógica. Devuelve falso si no existía o ya estaba inactivo.</summary>
    Task<bool> DarDeBajaAsync(int idCliente, int? idEmpleado, CancellationToken cancelacion);

    /// <summary>Reactiva un cliente dado de baja. Devuelve falso si no existía o ya estaba activo.</summary>
    Task<bool> ReactivarAsync(int idCliente, int? idEmpleado, CancellationToken cancelacion);
}