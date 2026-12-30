using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace TorreNotificaciones.Core.Datos;

public static class DatabaseBootstrapper
{
    private const int TotalFilasSemilla = 50_000;

    /// <summary>
    /// Aplica las migraciones pendientes y, si la tabla está vacía, carga datos de ejemplo.
    /// Usa un bloqueo de MySQL para que API y Worker no inicialicen al mismo tiempo.
    /// </summary>
    public static async Task InicializarAsync(TorreDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT GET_LOCK('torre_notificaciones_init', 60)", cancellationToken);
            await db.Database.MigrateAsync(cancellationToken);

            if (!await db.ColaMensajes.AnyAsync(cancellationToken))
            {
                await SembrarAsync(db, cancellationToken);
                logger.LogInformation("Base de datos sembrada con {Total} mensajes de ejemplo", TotalFilasSemilla);
            }
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("SELECT RELEASE_LOCK('torre_notificaciones_init')", CancellationToken.None);
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task SembrarAsync(TorreDbContext db, CancellationToken cancellationToken)
    {
        // Datos de ejemplo para desarrollo local (no usar en producción):
        // 45.000 enviados, 2.500 con error y 2.500 pendientes.
        await db.Database.ExecuteSqlRawAsync("SET SESSION cte_max_recursion_depth = 100000", cancellationToken);

        const string sql = """
            INSERT INTO ColaMensajes (Id, Telefono, Texto, Estado, CreadoEn, EnviadoEn)
            WITH RECURSIVE seq(n) AS (
                SELECT 1
                UNION ALL
                SELECT n + 1 FROM seq WHERE n < 50000
            )
            SELECT
                UUID(),
                CONCAT('+57300', LPAD(FLOOR(RAND(n) * 10000000), 7, '0')),
                CONCAT('Mensaje de ejemplo #', n),
                CASE WHEN n <= 45000 THEN 'Enviado' WHEN n <= 47500 THEN 'Error' ELSE 'Pendiente' END,
                DATE_SUB(UTC_TIMESTAMP(6), INTERVAL (50000 - n) SECOND),
                CASE WHEN n <= 45000 THEN DATE_SUB(UTC_TIMESTAMP(6), INTERVAL (50000 - n) SECOND) ELSE NULL END
            FROM seq;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }
}
