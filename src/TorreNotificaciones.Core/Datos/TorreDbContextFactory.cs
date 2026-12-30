using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TorreNotificaciones.Core.Datos;

/// <summary>
/// Fábrica de diseño para las herramientas de EF Core (migraciones).
/// </summary>
public class TorreDbContextFactory : IDesignTimeDbContextFactory<TorreDbContext>
{
    public TorreDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TorreDbContext>()
            .UseMySql(
                "Server=localhost;Port=3307;Database=torre_notificaciones;User=torre;Password=torre_pass;",
                new MySqlServerVersion(new Version(8, 0, 36)))
            .Options;

        return new TorreDbContext(options);
    }
}
