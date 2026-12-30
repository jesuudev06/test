using System.Text.Json;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using TorreNotificaciones.Core.Datos;
using TorreNotificaciones.Core.Mensajeria;
using TorreNotificaciones.Core.Modelos;
using TorreNotificaciones.Mensajeria;

namespace TorreNotificaciones.Dispatcher;

/// <summary>
/// Consume los eventos MensajeEncolado desde Kafka, envía el mensaje a Meta y
/// actualiza el estado en la base de datos. Usa un lock distribuido en Redis
/// para evitar procesar dos veces el mismo mensaje.
/// </summary>
public sealed class KafkaConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConnectionMultiplexer _redis;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(
        IServiceScopeFactory scopeFactory,
        IConnectionMultiplexer redis,
        KafkaOptions options,
        ILogger<KafkaConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _redis = redis;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = "torre-dispatcher",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(_options.Topic);

        while (!stoppingToken.IsCancellationRequested)
        {
            ConsumeResult<string, string>? resultado;

            try
            {
                resultado = consumer.Consume(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Error consumiendo de Kafka");
                continue;
            }

            if (resultado?.Message?.Value is null)
            {
                continue;
            }

            var evento = JsonSerializer.Deserialize<MensajeEncoladoEvent>(resultado.Message.Value);
            if (evento is null)
            {
                consumer.Commit(resultado);
                continue;
            }

            var lockKey = $"lock:mensaje:{evento.Id}";
            var lockTomado = await _redis.GetDatabase().StringSetAsync(
                lockKey, "1", TimeSpan.FromSeconds(30), When.NotExists);

            if (!lockTomado)
            {
                _logger.LogInformation("Mensaje {MensajeId} ya está siendo procesado por otro Dispatcher", evento.Id);
                consumer.Commit(resultado);
                continue;
            }

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TorreDbContext>();
            var meta = scope.ServiceProvider.GetRequiredService<IMetaWhatsAppClient>();

            var mensaje = await db.ColaMensajes.FirstOrDefaultAsync(m => m.Id == evento.Id, stoppingToken);
            if (mensaje is not null)
            {
                try
                {
                    await meta.EnviarAsync(mensaje, stoppingToken);
                    mensaje.Estado = EstadoMensaje.Enviado;
                    mensaje.EnviadoEn = DateTimeOffset.UtcNow;
                }
                catch (Exception ex)
                {
                    mensaje.Estado = EstadoMensaje.Error;
                    _logger.LogWarning(ex, "Error enviando el mensaje {MensajeId}", mensaje.Id);
                }

                await db.SaveChangesAsync(stoppingToken);
            }

            consumer.Commit(resultado);
        }
    }
}
