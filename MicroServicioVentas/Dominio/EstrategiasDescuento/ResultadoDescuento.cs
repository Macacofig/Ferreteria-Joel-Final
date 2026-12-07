namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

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
