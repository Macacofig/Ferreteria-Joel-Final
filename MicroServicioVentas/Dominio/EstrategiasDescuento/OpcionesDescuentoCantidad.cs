namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>Configuración de la estrategia por cantidad e importe mínimo.</summary>
public sealed class OpcionesDescuentoCantidad
{
    public bool Activa { get; set; } = true;

    public int CantidadMinima { get; set; } = 10;

    public decimal ImporteMinimo { get; set; } = 1000m;

    public decimal Porcentaje { get; set; } = 5m;
}
