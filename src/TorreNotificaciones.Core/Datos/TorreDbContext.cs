using Microsoft.EntityFrameworkCore;
using TorreNotificaciones.Core.Modelos;

namespace TorreNotificaciones.Core.Datos;

public class TorreDbContext : DbContext
{
    public TorreDbContext(DbContextOptions<TorreDbContext> options) : base(options)
    {
    }

    public DbSet<MensajeCola> ColaMensajes => Set<MensajeCola>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var mensaje = modelBuilder.Entity<MensajeCola>();
        mensaje.ToTable("ColaMensajes");
        mensaje.HasKey(m => m.Id);
        mensaje.Property(m => m.Id).ValueGeneratedNever();
        mensaje.Property(m => m.Telefono).HasMaxLength(20).IsRequired();
        mensaje.Property(m => m.Texto).HasMaxLength(1000).IsRequired();
        mensaje.Property(m => m.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        mensaje.Property(m => m.CreadoEn).IsRequired();
        mensaje.Property(m => m.EnviadoEn);
        mensaje.HasIndex(m => m.Estado);
    }
}
