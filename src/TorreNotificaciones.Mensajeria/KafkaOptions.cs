namespace TorreNotificaciones.Mensajeria;

public sealed class KafkaOptions
{
    public string BootstrapServers { get; init; } = "localhost:9092";
    public string Topic { get; init; } = "mensajes-encolados";
}
