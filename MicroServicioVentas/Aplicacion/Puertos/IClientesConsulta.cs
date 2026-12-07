using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>Gateway de consulta/alta de clientes (MicroServicioClientes).</summary>
public interface IClientesConsulta
{
    Task<Result<IReadOnlyList<ClienteConsulta>>> BuscarAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<ClienteConsulta>> ObtenerAsync(
        int idCliente,
        string? token,
        CancellationToken ct = default);

    Task<Result<ClienteConsulta>> CrearAsync(
        DatosClienteNuevo datos,
        string? token,
        CancellationToken ct = default);
}
