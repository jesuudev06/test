using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Quartz;
using TorreNotificaciones.Core.Datos;
using TorreNotificaciones.Core.Mensajeria;
using TorreNotificaciones.Core.Modelos;

namespace TorreNotificaciones.Core.Jobs;

[DisallowConcurrentExecution]
public class EnvioMensajesJob : IJob
{
    // Tamaño de lote fijo (decisión del equipo anterior)
    private const int TamanoLote = 50;

    private readonly TorreDbContext _db;
    private readonly IMetaWhatsAppClient _meta;
    private readonly ILogger<EnvioMensajesJob> _logger;

    public EnvioMensajesJob(TorreDbContext db, IMetaWhatsAppClient meta, ILogger<EnvioMensajesJob> logger)
    {
        _db = db;
        _meta = meta;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        var cancellationToken = context.CancellationToken;

        var pendientes = await _db.ColaMensajes
            .Where(m => m.Estado == EstadoMensaje.Pendiente)
            .OrderBy(m => m.CreadoEn)
            .Take(TamanoLote)
            .ToListAsync(cancellationToken);

        if (pendientes.Count == 0)
        {
            _logger.LogInformation("No hay mensajes pendientes.");
            return;
        }

        var enviados = 0;
        var fallidos = 0;

        foreach (var mensaje in pendientes)
        {
            try
            {
                await _meta.EnviarAsync(mensaje, cancellationToken);
                mensaje.Estado = EstadoMensaje.Enviado;
                mensaje.EnviadoEn = DateTimeOffset.UtcNow;
                enviados++;
            }
            catch (Exception ex)
            {
                mensaje.Estado = EstadoMensaje.Error;
                fallidos++;
                _logger.LogWarning(ex, "Error enviando el mensaje {MensajeId}", mensaje.Id);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        var restantes = await _db.ColaMensajes.CountAsync(m => m.Estado == EstadoMensaje.Pendiente, cancellationToken);

        _logger.LogInformation(
            "Corrida del job: {Enviados} enviados, {Fallidos} fallidos, {Pendientes} pendientes en total",
            enviados, fallidos, restantes);
    }
}
