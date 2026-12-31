using Microsoft.EntityFrameworkCore;
using TorreNotificaciones.Core.Datos;
using TorreNotificaciones.Core.Modelos;
using TorreNotificaciones.Mensajeria;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Default");

builder.Services.AddDbContext<TorreDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddSingleton(new KafkaOptions
{
    BootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092",
    Topic = builder.Configuration["Kafka:Topic"] ?? "mensajes-encolados"
});

builder.Services.AddSingleton<IProductorEventos, KafkaProductorEventos>();

var app = builder.Build();

await EsperarBaseDeDatosAsync(app);

app.MapGet("/health", async (TorreDbContext db) =>
{
    var conectado = await db.Database.CanConnectAsync();
    return conectado
        ? Results.Ok(new { estado = "ok" })
        : Results.Problem("Base de datos no disponible", statusCode: 503);
});

app.MapPost("/api/mensajes", async (CrearMensajeRequest request, TorreDbContext db, IProductorEventos productor) =>
{
    if (string.IsNullOrWhiteSpace(request.Telefono) || string.IsNullOrWhiteSpace(request.Texto))
    {
        return Results.BadRequest(new { error = "telefono y texto son obligatorios" });
    }

    var mensaje = new MensajeCola
    {
        Id = Guid.NewGuid(),
        Telefono = request.Telefono,
        Texto = request.Texto,
        Estado = EstadoMensaje.Pendiente,
        CreadoEn = DateTimeOffset.UtcNow
    };

    db.ColaMensajes.Add(mensaje);
    await db.SaveChangesAsync();

    // Arquitectura orientada a eventos: se publica el evento para que el Dispatcher lo consuma.
    await productor.PublicarAsync(new MensajeEncoladoEvent(
        mensaje.Id, mensaje.Telefono, mensaje.Texto, mensaje.CreadoEn));

    return Results.Created($"/api/mensajes/{mensaje.Id}", new
    {
        id = mensaje.Id,
        estado = mensaje.Estado.ToString()
    });
});

app.MapGet("/api/mensajes/{id:guid}", async (Guid id, TorreDbContext db) =>
{
    var mensaje = await db.ColaMensajes
        .AsNoTracking()
        .FirstOrDefaultAsync(m => m.Id == id);

    return mensaje is null
        ? Results.NotFound()
        : Results.Ok(new
        {
            id = mensaje.Id,
            telefono = mensaje.Telefono,
            texto = mensaje.Texto,
            estado = mensaje.Estado.ToString(),
            creadoEn = mensaje.CreadoEn,
            enviadoEn = mensaje.EnviadoEn
        });
});

app.Run();

static async Task EsperarBaseDeDatosAsync(WebApplication app)
{
    const int maxIntentos = 20;

    for (var intento = 1; ; intento++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TorreDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseBootstrapper");
            await DatabaseBootstrapper.InicializarAsync(db, logger);
            break;
        }
        catch (Exception ex) when (intento < maxIntentos)
        {
            app.Logger.LogWarning(
                "Base de datos no disponible (intento {Intento}/{Max}): {Mensaje}",
                intento, maxIntentos, ex.Message);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

public sealed record CrearMensajeRequest(string Telefono, string Texto);
