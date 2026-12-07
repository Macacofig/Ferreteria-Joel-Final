namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Fila del historial con el nombre del cliente.</summary>
public sealed class VentaListadoDto
{
    public VentaDto Venta { get; set; } = new();

    public string NombreCliente { get; set; } = string.Empty;
}
