using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using TorreNotificaciones.Core.Datos;
using TorreNotificaciones.Core.Mensajeria;
using TorreNotificaciones.Dispatcher;
using TorreNotificaciones.Mensajeria;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Default");

builder.Services.AddDbContext<TorreDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddSingleton<IMetaWhatsAppClient, SimulatedMetaWhatsAppClient>();

builder.Services.AddSingleton(new KafkaOptions
{
    BootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092",
    Topic = builder.Configuration["Kafka:Topic"] ?? "mensajes-encolados"
});

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379"));

builder.Services.AddHostedService<KafkaConsumerService>();

var host = builder.Build();
await host.RunAsync();
