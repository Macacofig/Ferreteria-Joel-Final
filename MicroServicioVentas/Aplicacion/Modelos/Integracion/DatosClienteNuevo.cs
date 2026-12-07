namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Datos mínimos para crear un cliente desde el flujo de venta.</summary>
public sealed class DatosClienteNuevo
{
    public int? Ci { get; set; }

    public string? Extension { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Apellido { get; set; } = string.Empty;
}
