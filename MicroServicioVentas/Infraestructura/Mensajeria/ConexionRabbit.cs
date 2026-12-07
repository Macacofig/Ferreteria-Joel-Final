using System.Text;
using MicroServicioVentas.Dominio.Constantes;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MicroServicioVentas.Infraestructura.Mensajeria;

/// <summary>
/// Conexión única (Singleton) al broker. Mantiene un canal de publicación con
/// confirmaciones del publicador y entrega canales independientes a cada
/// consumidor. Si el canal se cierra se recrea en la siguiente publicación.
/// </summary>
public sealed class ConexionRabbit : IAsyncDisposable
{
    private readonly OpcionesRabbitMq _opciones;
    private readonly ConnectionFactory _fabrica;
    private readonly SemaphoreSlim _creacion = new(1, 1);
    private readonly SemaphoreSlim _publicacion = new(1, 1);
    private IConnection? _conexion;
    private IChannel? _canal;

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

    /// <summary>Obtiene la conexión compartida, creándola si no existe.</summary>
    public async Task<IConnection> ObtenerConexionAsync(
        CancellationToken ct = default)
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

    /// <summary>Canal nuevo para un consumidor; cada consumidor lo libera.</summary>
    public async Task<IChannel> CrearCanalConsumoAsync(
        CancellationToken ct = default)
    {
        IConnection conexion = await ObtenerConexionAsync(ct);
        IChannel canal = await conexion.CreateChannelAsync(cancellationToken: ct);
        await DeclararTopologiaAsync(canal, ct);
        return canal;
    }

    /// <summary>Publica con confirmación del broker; lanza si no se confirma.</summary>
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

    /// <summary>Declara el exchange, la cola y los bindings de la saga.</summary>
    public async Task DeclararTopologiaAsync(
        IChannel canal,
        CancellationToken ct = default)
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
            routingKey: "producto.actualizado",
            cancellationToken: ct);

        await canal.QueueBindAsync(
            queue: _opciones.Cola,
            exchange: _opciones.Exchange,
            routingKey: "venta.cancelada",
            cancellationToken: ct);

        // Cola de Productos: se declara también aquí para que los comandos de
        // stock no se pierdan si Productos aún no ha arrancado.
        await canal.QueueDeclareAsync(
            queue: ColasSaga.Productos,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        await canal.QueueBindAsync(
            queue: ColasSaga.Productos,
            exchange: _opciones.Exchange,
            routingKey: "producto.descontar",
            cancellationToken: ct);

        await canal.QueueBindAsync(
            queue: ColasSaga.Productos,
            exchange: _opciones.Exchange,
            routingKey: "producto.restaurar",
            cancellationToken: ct);

        // Cola de Reportes: el comprobante se encola aunque Reportes arranque
        // unos segundos después que Ventas.
        await canal.QueueDeclareAsync(
            queue: ColasSaga.Reportes,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        await canal.QueueBindAsync(
            queue: ColasSaga.Reportes,
            exchange: _opciones.Exchange,
            routingKey: EventosSaga.VentaCompletada,
            cancellationToken: ct);
    }

    private async Task<IChannel> ObtenerCanalPublicacionAsync(
        CancellationToken ct)
    {
        if (_canal is { IsOpen: true })
        {
            return _canal;
        }

        IConnection conexion = await ObtenerConexionAsync(ct);

        CreateChannelOptions opcionesCanal = new(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        IChannel canal = await conexion.CreateChannelAsync(opcionesCanal, ct);
        await DeclararTopologiaAsync(canal, ct);

        _canal = canal;
        return canal;
    }

    public async ValueTask DisposeAsync()
    {
        if (_canal is not null)
        {
            await _canal.DisposeAsync();
        }

        if (_conexion is not null)
        {
            await _conexion.DisposeAsync();
        }

        _creacion.Dispose();
        _publicacion.Dispose();
    }
}
