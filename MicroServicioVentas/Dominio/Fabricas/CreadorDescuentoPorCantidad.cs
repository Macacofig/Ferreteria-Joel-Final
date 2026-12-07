using MicroServicioVentas.Dominio.EstrategiasDescuento;

namespace MicroServicioVentas.Dominio.Fabricas;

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
