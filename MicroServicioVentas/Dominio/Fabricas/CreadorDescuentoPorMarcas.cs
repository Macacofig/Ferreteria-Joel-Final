using MicroServicioVentas.Dominio.EstrategiasDescuento;

namespace MicroServicioVentas.Dominio.Fabricas;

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
