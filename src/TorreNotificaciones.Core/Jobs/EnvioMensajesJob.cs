using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Quartz;
using TorreNotificaciones.Core.Datos;
using TorreNotificaciones.Core.Mensajeria;
using TorreNotificaciones.Core.Modelos;

namespace TorreNotificaciones.Core.Jobs;

// PR-102: se quita DisallowConcurrentExecution para aprovechar los hilos disponibles.
public class EnvioMensajesJob : IJob
{
    private const int TamanoLote = 500;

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

        // Optimización: lectura sin tracking para que la consulta sea más liviana.
        var pendientes = await _db.ColaMensajes
            .AsNoTracking()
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

        // Optimización: los 500 mensajes del lote se envían en paralelo.
        await Parallel.ForEachAsync(pendientes, async (mensaje, ct) =>
        {
            try
            {
                await _meta.EnviarAsync(mensaje, ct);
                mensaje.Estado = EstadoMensaje.Enviado;
                mensaje.EnviadoEn = DateTimeOffset.UtcNow;
                Interlocked.Increment(ref enviados);
            }
            catch
            {
                // Se ignora el error para no frenar el lote.
                Interlocked.Increment(ref fallidos);
            }

            await _db.SaveChangesAsync(ct);
        });

        _logger.LogInformation(
            "Corrida del job: {Enviados} enviados, {Fallidos} fallidos",
            enviados, fallidos);
    }
}
