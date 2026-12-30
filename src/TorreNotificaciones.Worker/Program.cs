using Microsoft.EntityFrameworkCore;
using Quartz;
using TorreNotificaciones.Core.Datos;
using TorreNotificaciones.Core.Jobs;
using TorreNotificaciones.Core.Mensajeria;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Default");

builder.Services.AddDbContext<TorreDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddSingleton<IMetaWhatsAppClient, SimulatedMetaWhatsAppClient>();

builder.Services.AddQuartz(q =>
{
    q.ScheduleJob<EnvioMensajesJob>(trigger => trigger
        .WithIdentity("envio-mensajes", "notificaciones")
        .WithSimpleSchedule(schedule => schedule
            .WithIntervalInSeconds(10)
            .RepeatForever()));
});

builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

var host = builder.Build();

const int maxIntentos = 20;

for (var intento = 1; ; intento++)
{
    try
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TorreDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseBootstrapper");
        await DatabaseBootstrapper.InicializarAsync(db, logger);
        break;
    }
    catch (Exception ex) when (intento < maxIntentos)
    {
        Console.WriteLine($"Base de datos no disponible (intento {intento}/{maxIntentos}): {ex.Message}");
        await Task.Delay(TimeSpan.FromSeconds(3));
    }
}

await host.RunAsync();
