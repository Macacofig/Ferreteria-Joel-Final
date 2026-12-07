using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MicroServicioProductos.Infraestructura.Mensajeria;

/// <summary>
/// Conexión única al broker para el microservicio de productos. Declara la
/// cola <c>productoCola</c> enlazada a los comandos de stock de la saga de
/// ventas y expone un canal de publicación con confirmaciones.
/// </summary>
public sealed class ConexionRabbit : IAsyncDisposable
{
    private readonly OpcionesRabbitMq _opciones;
    private readonly ConnectionFactory _fabrica;
    private readonly SemaphoreSlim _creacion = new(1, 1);
    private readonly SemaphoreSlim _publicacion = new(1, 1);
    private IConnection? _conexion;
    private IChannel? _canalPublicacion;

    public ConexionRabbit(IOptions<OpcionesRabbitMq> opciones)
    {
        _opciones = opciones.Value;

        _fabrica = new ConnectionFactory
        {
            HostName = _opciones.Host,
            Port = _opciones.Port,
            UserName = _opciones.Usuario,
            Password = _opciones.Clave,
            VirtualHost = _opciones.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };
    }

    public string Cola => _opciones.Cola;

    public async Task<IConnection> ObtenerConexionAsync(CancellationToken ct = default)
    {
        if (_conexion is { IsOpen: true })
        {
            return _conexion;
        }

        await _creacion.WaitAsync(ct);

        try
        {
            if (_conexion is not { IsOpen: true })
            {
                _conexion = await _fabrica.CreateConnectionAsync(ct);
            }

            return _conexion;
        }
        finally
        {
            _creacion.Release();
        }
    }

    public async Task<IChannel> CrearCanalConsumoAsync(CancellationToken ct = default)
    {
        IConnection conexion = await ObtenerConexionAsync(ct);
        IChannel canal = await conexion.CreateChannelAsync(cancellationToken: ct);

        await DeclararTopologiaAsync(canal, ct);

        return canal;
    }

    public async Task PublicarAsync(
        string routingKey,
        string tipo,
        string contenido,
        CancellationToken ct = default)
    {
        await _publicacion.WaitAsync(ct);

        try
        {
            IChannel canal = await ObtenerCanalPublicacionAsync(ct);

            BasicProperties propiedades = new()
            {
                ContentType = "application/json",
                ContentEncoding = "utf-8",
                DeliveryMode = DeliveryModes.Persistent,
                Type = tipo,
                Timestamp = new AmqpTimestamp(
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            await canal.BasicPublishAsync(
                exchange: _opciones.Exchange,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: propiedades,
                body: Encoding.UTF8.GetBytes(contenido),
                cancellationToken: ct);
        }
        finally
        {
            _publicacion.Release();
        }
    }

    private async Task DeclararTopologiaAsync(IChannel canal, CancellationToken ct)
    {
        await canal.ExchangeDeclareAsync(
            exchange: _opciones.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: ct);

        await canal.QueueDeclareAsync(
            queue: _opciones.Cola,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        await canal.QueueBindAsync(
            queue: _opciones.Cola,
            exchange: _opciones.Exchange,
            routingKey: "producto.descontar",
            cancellationToken: ct);

        await canal.QueueBindAsync(
            queue: _opciones.Cola,
            exchange: _opciones.Exchange,
            routingKey: "producto.restaurar",
            cancellationToken: ct);
    }

    private async Task<IChannel> ObtenerCanalPublicacionAsync(CancellationToken ct)
    {
        if (_canalPublicacion is { IsOpen: true })
        {
            return _canalPublicacion;
        }

        IConnection conexion = await ObtenerConexionAsync(ct);

        CreateChannelOptions opcionesCanal = new(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        IChannel canal = await conexion.CreateChannelAsync(opcionesCanal, ct);
        await DeclararTopologiaAsync(canal, ct);

        _canalPublicacion = canal;
        return canal;
    }

    public async ValueTask DisposeAsync()
    {
        if (_canalPublicacion is not null)
        {
            await _canalPublicacion.DisposeAsync();
        }

        if (_conexion is not null)
        {
            await _conexion.DisposeAsync();
        }

        _creacion.Dispose();
        _publicacion.Dispose();
    }
}
