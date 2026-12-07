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

/// <summary>Creador concreto de la estrategia por cantidad y precio mínimo.</summary>
public sealed class CreadorDescuentoPorCantidad : CreadorEstrategiaDescuento
{
    private readonly OpcionesDescuentoCantidad _opciones;

    public CreadorDescuentoPorCantidad(OpcionesDescuentoCantidad opciones)
    {
        _opciones = opciones;
    }

    public override IEstrategiaDescuento Crear() =>
        new DescuentoPorCantidadYPrecio(_opciones);
}

/// <summary>Creador concreto de la estrategia por marcas participantes.</summary>
public sealed class CreadorDescuentoPorMarcas : CreadorEstrategiaDescuento
{
    private readonly OpcionesDescuentoMarcas _opciones;

    public CreadorDescuentoPorMarcas(OpcionesDescuentoMarcas opciones)
    {
        _opciones = opciones;
    }

    public override IEstrategiaDescuento Crear() =>
        new DescuentoPorMarcas(_opciones);
}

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
