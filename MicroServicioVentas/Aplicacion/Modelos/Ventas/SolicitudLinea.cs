namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Línea solicitada: solo producto y cantidad, nunca el precio.</summary>
public sealed class SolicitudLinea
{
    public int IdProducto { get; set; }

    public int Cantidad { get; set; }
}
