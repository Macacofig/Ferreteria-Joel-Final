namespace MicroServicioProductos.Infraestructura.Mensajeria;

/// <summary>Parámetros de conexión y topología de RabbitMQ para el stock.</summary>
public sealed class OpcionesRabbitMq
{
    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string Usuario { get; set; } = "guest";

    public string Clave { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    public string Exchange { get; set; } = "ventascanal";

    public string Cola { get; set; } = "productoCola";
}
