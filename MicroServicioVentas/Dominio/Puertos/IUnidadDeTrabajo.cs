namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>Unidad de trabajo: agrupa venta, detalle, saga y outbox en un commit.</summary>
public interface IUnidadDeTrabajo
{
    Task IniciarAsync(CancellationToken ct = default);

    Task ConfirmarAsync(CancellationToken ct = default);

    Task RevertirAsync();
}
