namespace MicroServicioReportes.Infraestructura.Mensajeria;

/// <summary>Configuración de RabbitMQ para el microservicio de reportes.</summary>
public sealed class OpcionesRabbitMq
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Usuario { get; set; } = "guest";
    public string Clave { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string Exchange { get; set; } = "ventascanal";
    public string Cola { get; set; } = "reporteCola";
}
