using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MicroServicioReportes.Infraestructura.Mensajeria;

/// <summary>
/// Conexión única (Singleton) al broker para el microservicio de reportes.
/// Declara el exchange y una cola propia enlazada al evento <c>venta.completada</c>.
/// </summary>
public sealed class ConexionRabbit : IAsyncDisposable
{
    private readonly OpcionesRabbitMq _opciones;
    private readonly ConnectionFactory _fabrica;
    private readonly SemaphoreSlim _creacion = new(1, 1);
    private IConnection? _conexion;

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

    public string Exchange => _opciones.Exchange;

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

    /// <summary>Canal nuevo para el consumidor, con la topología declarada.</summary>
    public async Task<IChannel> CrearCanalConsumoAsync(CancellationToken ct = default)
    {
        IConnection conexion = await ObtenerConexionAsync(ct);
        IChannel canal = await conexion.CreateChannelAsync(cancellationToken: ct);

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
            routingKey: "venta.completada",
            cancellationToken: ct);

        return canal;
    }

    public async ValueTask DisposeAsync()
    {
        if (_conexion is not null)
        {
            await _conexion.DisposeAsync();
        }

        _creacion.Dispose();
    }
}
