namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>
/// Estrategia 2: suma las unidades de productos de las marcas participantes y
/// aplica el porcentaje configurado sobre el importe de esas marcas.
/// </summary>
public sealed class DescuentoPorMarcas : IEstrategiaDescuento
{
    private readonly OpcionesDescuentoMarcas _opciones;
    private readonly HashSet<string> _marcas;

    public DescuentoPorMarcas(OpcionesDescuentoMarcas opciones)
    {
        _opciones = opciones;
        _marcas = new HashSet<string>(
            opciones.Marcas ?? new List<string>(),
            StringComparer.OrdinalIgnoreCase);
    }

    public string Nombre => "Descuento por marcas participantes";

    public bool Activa => _opciones.Activa && _marcas.Count > 0;

    public ResultadoDescuento Calcular(ContextoDescuento contexto)
    {
        if (!Activa)
        {
            return ResultadoDescuento.NoAplicado(Nombre, "Estrategia desactivada.");
        }

        List<LineaDescuento> participantes = contexto.Lineas
            .Where(l => _marcas.Contains(l.Marca))
            .ToList();

        int cantidad = participantes.Sum(l => l.Cantidad);

        if (cantidad < _opciones.CantidadMinima)
        {
            return ResultadoDescuento.NoAplicado(
                Nombre,
                $"Se requieren al menos {_opciones.CantidadMinima} unidades de las marcas " +
                string.Join(", ", _marcas) + ".");
        }

        decimal importeParticipante = Math.Round(
            participantes.Sum(l => l.Importe),
            2);

        decimal monto = Math.Round(
            importeParticipante * (_opciones.Porcentaje / 100m),
            2);

        return new ResultadoDescuento(
            true,
            Nombre,
            monto,
            $"{_opciones.Porcentaje:0.##}% por {cantidad} unidades de las marcas " +
            string.Join(", ", _marcas) + $" ({importeParticipante:N2} Bs).");
    }
}
