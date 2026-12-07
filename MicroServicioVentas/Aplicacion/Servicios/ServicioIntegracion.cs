using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Casos de uso de integración del frontend con Clientes y Productos. Ventas
/// actúa como fachada de esos dos servicios para que la UI tenga un único
/// punto de acceso, sin compartir bases de datos.
/// </summary>
public sealed class ServicioIntegracion : IServicioIntegracion
{
    private readonly IClientesConsulta _clientes;
    private readonly IProductosConsulta _productos;

    public ServicioIntegracion(
        IClientesConsulta clientes,
        IProductosConsulta productos)
    {
        _clientes = clientes;
        _productos = productos;
    }

    public Task<Result<IReadOnlyList<ClienteConsulta>>> BuscarClientesAsync(
        string termino,
        string? token,
        CancellationToken ct = default) =>
        _clientes.BuscarAsync(termino ?? string.Empty, token, ct);

    public Task<Result<ClienteConsulta>> CrearClienteAsync(
        DatosClienteNuevo datos,
        string? token,
        CancellationToken ct = default)
    {
        if (datos is null)
        {
            return Task.FromResult(Result.Fallo<ClienteConsulta>(
                "Los datos del cliente son obligatorios."));
        }

        if (string.IsNullOrWhiteSpace(datos.Nombre)
            || string.IsNullOrWhiteSpace(datos.Apellido))
        {
            return Task.FromResult(Result.Fallo<ClienteConsulta>(
                "El nombre y el apellido del cliente son obligatorios."));
        }

        if (datos.Ci is <= 0)
        {
            return Task.FromResult(Result.Fallo<ClienteConsulta>(
                "La cédula de identidad debe ser un número mayor a cero."));
        }

        return _clientes.CrearAsync(datos, token, ct);
    }

    public Task<Result<IReadOnlyList<ProductoConsulta>>> BuscarProductosAsync(
        string termino,
        string? token,
        CancellationToken ct = default) =>
        _productos.BuscarAsync(termino ?? string.Empty, token, ct);

    public Task<Result<IReadOnlyList<ProductoConsulta>>> CatalogoProductosAsync(
        bool soloActivos,
        string? token,
        CancellationToken ct = default) =>
        _productos.CatalogoAsync(soloActivos, token, ct);
}
