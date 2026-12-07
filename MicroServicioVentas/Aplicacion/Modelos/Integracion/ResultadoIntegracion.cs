using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Respuesta genérica de los gateways HTTP hacia otros servicios.</summary>
public sealed class ResultadoIntegracion<T>
{
    public bool Exito { get; set; }

    public string Mensaje { get; set; } = string.Empty;

    public T? Dato { get; set; }

    public TipoError TipoError { get; set; } = TipoError.Comunicacion;
}
