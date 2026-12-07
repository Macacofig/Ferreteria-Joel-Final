using MicroServicioVentas.Aplicacion.Modelos;

namespace MicroServicioVentas.Aplicacion.Puertos;

/// <summary>
/// Cálculo de líneas, subtotal, descuentos y total. Concentra la evaluación de
/// las estrategias (Strategy) para que las fachadas no conozcan sus detalles.
/// </summary>
public interface ICalculadoraVenta
{
    CalculoVenta Calcular(IReadOnlyList<LineaCalculada> lineas);
}
