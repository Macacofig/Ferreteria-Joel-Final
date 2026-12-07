namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>Línea que necesita una estrategia para evaluar sus condiciones.</summary>
public sealed record LineaDescuento(
    int IdProducto,
    string Nombre,
    string Marca,
    string Categoria,
    int Cantidad,
    decimal PrecioUnitario)
{
    public decimal Importe => Math.Round(PrecioUnitario * Cantidad, 2);
}

/// <summary>Contexto completo de la venta que reciben las estrategias.</summary>
public sealed record ContextoDescuento(IReadOnlyList<LineaDescuento> Lineas)
{
    public decimal Subtotal => Math.Round(Lineas.Sum(l => l.Importe), 2);

    public int CantidadTotal => Lineas.Sum(l => l.Cantidad);
}

/// <summary>Resultado que devuelve cada algoritmo de descuento.</summary>
public sealed record ResultadoDescuento(
    bool Aplicado,
    string Estrategia,
    decimal Monto,
    string Descripcion)
{
    public static ResultadoDescuento NoAplicado(string estrategia, string motivo) =>
        new(false, estrategia, 0m, motivo);
}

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

/// <summary>Configuración de la estrategia por cantidad e importe mínimo.</summary>
public sealed class OpcionesDescuentoCantidad
{
    public bool Activa { get; set; } = true;

    public int CantidadMinima { get; set; } = 10;

    public decimal ImporteMinimo { get; set; } = 1000m;

    public decimal Porcentaje { get; set; } = 5m;
}

/// <summary>Configuración de la estrategia por marcas participantes.</summary>
public sealed class OpcionesDescuentoMarcas
{
    public bool Activa { get; set; } = true;

    public List<string> Marcas { get; set; } = new();

    public int CantidadMinima { get; set; } = 5;

    public decimal Porcentaje { get; set; } = 8m;
}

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
