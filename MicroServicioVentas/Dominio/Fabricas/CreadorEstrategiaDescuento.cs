using MicroServicioVentas.Dominio.EstrategiasDescuento;

namespace MicroServicioVentas.Dominio.Fabricas;

/// <summary>
/// Producto del patrón Factory Method: cada creador concreto decide qué
/// estrategia de descuento instanciar y con qué configuración.
/// </summary>
public abstract class CreadorEstrategiaDescuento
{
    public abstract IEstrategiaDescuento Crear();
}
