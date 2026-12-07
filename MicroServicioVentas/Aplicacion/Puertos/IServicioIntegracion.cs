using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>
/// Casos de uso de integración que expone Ventas hacia el frontend para no
/// obligarlo a conocer las rutas internas de Clientes y Productos.
/// </summary>
public interface IServicioIntegracion
{
    Task<Result<IReadOnlyList<ClienteConsulta>>> BuscarClientesAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<ClienteConsulta>> CrearClienteAsync(
        DatosClienteNuevo datos,
        string? token,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductoConsulta>>> BuscarProductosAsync(
        string termino,
        string? token,
        CancellationToken ct = default);

    Task<Result<IReadOnlyList<ProductoConsulta>>> CatalogoProductosAsync(
        bool soloActivos,
        string? token,
        CancellationToken ct = default);
}
