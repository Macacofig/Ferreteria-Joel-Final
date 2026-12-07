namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Datos que la saga de anulación necesita para confirmar la baja.</summary>
public sealed class DatosAnulacion
{
    public string Motivo { get; set; } = string.Empty;

    public int IdEmpleado { get; set; }

    public string NombreEmpleado { get; set; } = string.Empty;
}
