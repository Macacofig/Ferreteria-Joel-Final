using MicroServicioVentas.Dominio.EstrategiasDescuento;

namespace MicroServicioVentas.Dominio.Fabricas;

/// <summary>
/// Fábrica central de estrategias. La fachada de ventas nunca conoce las
/// clases concretas: pide la colección de estrategias activas y las evalúa a
/// través de la abstracción común.
/// </summary>
public sealed class FabricaEstrategiasDescuento
{
    private readonly IReadOnlyList<CreadorEstrategiaDescuento> _creadores;

    public FabricaEstrategiasDescuento(
        OpcionesDescuentoCantidad cantidad,
        OpcionesDescuentoMarcas marcas)
    {
        _creadores = new CreadorEstrategiaDescuento[]
        {
            new CreadorDescuentoPorCantidad(cantidad),
            new CreadorDescuentoPorMarcas(marcas)
        };
    }

    public IReadOnlyList<IEstrategiaDescuento> CrearTodas() =>
        _creadores.Select(c => c.Crear()).ToList();
}
