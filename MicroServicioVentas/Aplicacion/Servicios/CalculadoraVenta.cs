using MicroServicioVentas.Aplicacion.Modelos;
using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Dominio.EstrategiasDescuento;
using MicroServicioVentas.Dominio.Fabricas;

namespace MicroServicioVentas.Aplicacion.Servicios;

/// <summary>
/// Caso de uso de cálculo de la venta. Obtiene las estrategias activas desde la
/// fábrica (Factory Method) y las evalúa a través de la abstracción común
/// (Strategy); la fachada nunca conoce las clases concretas.
/// </summary>
public sealed class CalculadoraVenta : ICalculadoraVenta
{
    private readonly FabricaEstrategiasDescuento _fabrica;

    public CalculadoraVenta(FabricaEstrategiasDescuento fabrica)
    {
        _fabrica = fabrica;
    }

    public CalculoVenta Calcular(IReadOnlyList<LineaCalculada> lineas)
    {
        ContextoDescuento contexto = new(
            lineas.Select(l => new LineaDescuento(
                l.IdProducto,
                l.Nombre,
                l.Marca,
                l.Categoria,
                l.Cantidad,
                l.Precio)).ToList());

        decimal subtotal = contexto.Subtotal;
        decimal descuento = 0m;
        List<string> detalles = new();

        foreach (IEstrategiaDescuento estrategia in _fabrica.CrearTodas())
        {
            if (!estrategia.Activa)
            {
                continue;
            }

            ResultadoDescuento resultado = estrategia.Calcular(contexto);

            if (!resultado.Aplicado || resultado.Monto <= 0m)
            {
                continue;
            }

            descuento += resultado.Monto;
            detalles.Add($"{resultado.Estrategia}: {resultado.Descripcion}");
        }

        // La suma de promociones nunca puede superar el importe de la venta.
        descuento = Math.Round(Math.Min(descuento, subtotal), 2);
        decimal total = Math.Round(subtotal - descuento, 2);

        return new CalculoVenta
        {
            Lineas = lineas,
            Subtotal = subtotal,
            Descuento = descuento,
            DescuentoDetalle = detalles.Count == 0
                ? "Sin descuentos aplicables."
                : string.Join(" | ", detalles),
            Total = total
        };
    }
}
