namespace TorreNotificaciones.Core.Mensajeria;

public sealed class MetaRateLimitException : Exception
{
    public TimeSpan RetryAfter { get; }

    public MetaRateLimitException(TimeSpan retryAfter)
        : base("429 Too Many Requests (simulado): límite de 20 envíos por segundo excedido")
    {
        RetryAfter = retryAfter;
    }
}
