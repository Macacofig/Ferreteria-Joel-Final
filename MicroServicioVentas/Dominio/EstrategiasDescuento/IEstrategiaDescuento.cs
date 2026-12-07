namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>
/// Abstracción común del patrón Strategy: incorporar una promoción nueva solo
/// requiere crear otra implementación, sin tocar la fachada de ventas.
/// </summary>
public interface IEstrategiaDescuento
{
    string Nombre { get; }

    bool Activa { get; }

    ResultadoDescuento Calcular(ContextoDescuento contexto);
}
