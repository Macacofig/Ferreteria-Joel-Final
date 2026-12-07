namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>
/// Estrategia 1: aplica un porcentaje cuando la venta alcanza la cantidad de
/// productos y el importe mínimo configurados.
/// </summary>
public sealed class DescuentoPorCantidadYPrecio : IEstrategiaDescuento
{
    private readonly OpcionesDescuentoCantidad _opciones;

    public DescuentoPorCantidadYPrecio(OpcionesDescuentoCantidad opciones)
    {
        _opciones = opciones;
    }

    public string Nombre => "Descuento por cantidad y precio mínimo";

    public bool Activa => _opciones.Activa;

    public ResultadoDescuento Calcular(ContextoDescuento contexto)
    {
        if (!Activa)
        {
            return ResultadoDescuento.NoAplicado(Nombre, "Estrategia desactivada.");
        }

        if (contexto.CantidadTotal < _opciones.CantidadMinima)
        {
            return ResultadoDescuento.NoAplicado(
                Nombre,
                $"Se requieren al menos {_opciones.CantidadMinima} unidades.");
        }

        if (contexto.Subtotal < _opciones.ImporteMinimo)
        {
            return ResultadoDescuento.NoAplicado(
                Nombre,
                $"Se requiere un importe mínimo de {_opciones.ImporteMinimo:N2} Bs.");
        }

        decimal monto = Math.Round(
            contexto.Subtotal * (_opciones.Porcentaje / 100m),
            2);

        return new ResultadoDescuento(
            true,
            Nombre,
            monto,
            $"{_opciones.Porcentaje:0.##}% por {contexto.CantidadTotal} unidades y " +
            $"un subtotal de {contexto.Subtotal:N2} Bs.");
    }
}
