using TorreNotificaciones.Core.Modelos;

namespace TorreNotificaciones.Core.Mensajeria;

/// <summary>
/// Simula la API de Meta WhatsApp Cloud. No hace llamadas reales:
/// - Latencia aleatoria entre 200 y 300 ms (promedio ~250 ms).
/// - 3 % de los envíos falla con error 503.
/// - Límite de 20 envíos por segundo: al superarlo lanza MetaRateLimitException (429).
/// </summary>
public sealed class SimulatedMetaWhatsAppClient : IMetaWhatsAppClient
{
    private const int LimitePorSegundo = 20;
    private const double ProbabilidadFallo = 0.03;

    private readonly Queue<long> _enviosUltimoSegundo = new();
    private readonly object _candado = new();

    public async Task EnviarAsync(MensajeCola mensaje, CancellationToken cancellationToken = default)
    {
        lock (_candado)
        {
            var ahora = Environment.TickCount64;
            while (_enviosUltimoSegundo.Count > 0 && ahora - _enviosUltimoSegundo.Peek() >= 1000)
            {
                _enviosUltimoSegundo.Dequeue();
            }

            if (_enviosUltimoSegundo.Count >= LimitePorSegundo)
            {
                throw new MetaRateLimitException(TimeSpan.FromSeconds(1));
            }

            _enviosUltimoSegundo.Enqueue(ahora);
        }

        await Task.Delay(Random.Shared.Next(200, 301), cancellationToken);

        if (Random.Shared.NextDouble() < ProbabilidadFallo)
        {
            throw new HttpRequestException("503 Service Unavailable (simulado)");
        }
    }
}
