namespace MicroServicioVentas.Dominio.EstrategiasDescuento;

/// <summary>Configuración de la estrategia por marcas participantes.</summary>
public sealed class OpcionesDescuentoMarcas
{
    public bool Activa { get; set; } = true;

    public List<string> Marcas { get; set; } = new();

    public int CantidadMinima { get; set; } = 5;

    public decimal Porcentaje { get; set; } = 8m;
}
