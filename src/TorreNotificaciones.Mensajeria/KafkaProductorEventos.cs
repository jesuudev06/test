using System.Text.Json;
using Confluent.Kafka;

namespace TorreNotificaciones.Mensajeria;

/// <summary>
/// Publica los mensajes encolados en el tópico de Kafka para que el Dispatcher
/// los consuma de forma desacoplada y escalable.
/// </summary>
public sealed class KafkaProductorEventos : IProductorEventos, IDisposable
{
    private readonly IProducer<string, string> _productor;
    private readonly string _topic;

    public KafkaProductorEventos(KafkaOptions options)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = options.BootstrapServers,
            Acks = Acks.All
        };

        _productor = new ProducerBuilder<string, string>(config).Build();
        _topic = options.Topic;
    }

    public async Task PublicarAsync(MensajeEncoladoEvent evento, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(evento);

        await _productor.ProduceAsync(
            _topic,
            new Message<string, string>
            {
                Key = evento.Id.ToString(),
                Value = payload
            },
            cancellationToken);
    }

    public void Dispose()
    {
        _productor.Dispose();
    }
}
