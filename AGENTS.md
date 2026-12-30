# Contexto del proyecto para asistentes de IA

> **Proyecto:** Torre de Notificaciones · **Última revisión:** 2025-08-14
> **Mantenido por:** equipo de Torre de Notificaciones (4 personas) · **Próxima revisión:** 2025-11
>
> Este documento resume el estado, la arquitectura, las convenciones y las
> decisiones del proyecto. Está pensado para que un asistente de IA pueda
> orientarse rápido antes de proponer cambios. Si algo no está aquí, revisa
> el código y la carpeta `contexto/`.

## 0. Mapa rápido

| Tema | Dónde está |
|---|---|
| Solución .NET 8 | `TorreNotificaciones.sln` |
| API HTTP | `src/TorreNotificaciones.Api/Program.cs` |
| Worker Quartz | `src/TorreNotificaciones.Worker/Program.cs` |
| Job de envío | `src/TorreNotificaciones.Core/Jobs/EnvioMensajesJob.cs` |
| Acceso a datos | `src/TorreNotificaciones.Core/Datos/TorreDbContext.cs` |
| Migraciones | `src/TorreNotificaciones.Core/Migrations/` |
| Proveedor simulado | `src/TorreNotificaciones.Core/Mensajeria/SimulatedMetaWhatsAppClient.cs` |
| Pruebas | `src/TorreNotificaciones.Tests/` |
| Contexto del negocio | `contexto/` |
| Ejemplos de petición | `contexto/ejemplos/` |

## 1. Resumen del sistema

Torre de Notificaciones es el servicio que usa Interrapidísimo para enviar
mensajes de WhatsApp a clientes: códigos de verificación, avisos de estado de
guías y notificaciones transaccionales. Los sistemas internos llaman a la API
para encolar un mensaje; un proceso en segundo plano lo envía a la API de Meta
(WhatsApp Cloud API) y guarda el resultado.

Flujo:

1. Un sistema cliente hace `POST /api/mensajes` con teléfono y texto.
2. La API inserta una fila en `ColaMensajes` (MySQL) con estado `Pendiente`.
3. Cada 10 segundos el job de Quartz toma hasta 50 mensajes pendientes, los
   envía a Meta y actualiza su estado a `Enviado` o `Error`.
4. Operación y Soporte consultan el estado de un mensaje con
   `GET /api/mensajes/{id}`.

No hay interfaz gráfica en este repositorio: es solo el backend.

## 2. Arquitectura

```
+------------------+      POST /api/mensajes      +-------------------------+
| Sistema cliente  | ---------------------------> | TorreNotificaciones.Api  |
+------------------+                              |  (ASP.NET Core, :8080)   |
                                                  +-----------+-------------+
                                                              | EF Core
                                                              v
                                                  +-------------------------+
                                                  |  MySQL 8  (ColaMensajes) |
                                                  +-------------+-----------+
                                                                ^
                                                                | SELECT / UPDATE
                                                  +-------------+-----------+
                                                  | TorreNotificaciones.    |
                                                  | Worker (Quartz, cada     |
                                                  | 10 s)                    |
                                                  +-------------+-----------+
                                                                | IMetaWhatsAppClient
                                                                v
                                                  +-------------------------+
                                                  | Meta WhatsApp Cloud API  |
                                                  | (simulada en este repo)  |
                                                  +-------------------------+
```

- **Un solo repositorio**, una solución .NET 8 con cuatro proyectos.
- **Sin infraestructura adicional:** no hay colas externas, caché ni
  servicios aparte. MySQL, la API y el worker corren en Docker Compose.
- **Una sola instancia de la API y una del worker** en el `docker-compose`
  base.
- La API solo escribe filas `Pendiente`; el worker es el único que envía a
  Meta.

### Decisiones de arquitectura vigentes

- EF Core con Pomelo MySQL (`Pomelo.EntityFrameworkCore.MySql` 8.0.3 sobre
  EF Core 8.0.34).
- Quartz.NET 3.22.17 con `Quartz.Extensions.Hosting`; el job se registra con
  un `SimpleSchedule` de 10 s y `[DisallowConcurrentExecution]`.
- El proveedor de WhatsApp está **simulado** para poder correr y probar sin
  credenciales: `SimulatedMetaWhatsAppClient`.
- Los secretos reales (credenciales de Meta, cadena de conexión de
  producción) no viven en el repositorio.

## 3. Estructura del repositorio

```
.
├── TorreNotificaciones.sln
├── docker-compose.yml
├── README.md
├── AGENTS.md / CLAUDE.md / GEMINI.md   # contexto para asistentes de IA
├── dotnet-tools.json                   # manifiesto de herramientas (dotnet-ef)
├── contexto/                           # métricas, contratos y reportes del negocio
│   ├── metricas-operacion.md
│   ├── acuerdo-servicio.md
│   ├── proveedor-meta.md
│   ├── reporte-soporte.md
│   ├── bitacora-operacion.md
│   ├── memo-arquitecto.md
│   └── ejemplos/
│       └── peticion-mensaje.json
└── src/
    ├── TorreNotificaciones.Core/        # biblioteca compartida
    │   ├── Datos/
    │   │   ├── TorreDbContext.cs
    │   │   ├── TorreDbContextFactory.cs  # fábrica para dotnet ef
    │   │   └── DatabaseBootstrapper.cs   # migra y siembra al arrancar
    │   ├── Jobs/
    │   │   └── EnvioMensajesJob.cs       # job de Quartz
    │   ├── Mensajeria/
    │   │   ├── IMetaWhatsAppClient.cs
    │   │   ├── SimulatedMetaWhatsAppClient.cs
    │   │   └── MetaRateLimitException.cs
    │   ├── Modelos/
    │   │   ├── EstadoMensaje.cs
    │   │   └── MensajeCola.cs
    │   └── Migrations/                  # migraciones EF Core
    ├── TorreNotificaciones.Api/         # ASP.NET Core Minimal API
    ├── TorreNotificaciones.Worker/      # host de Quartz
    └── TorreNotificaciones.Tests/       # pruebas xUnit
```

## 4. Modelo de datos

Tabla `ColaMensajes` (MySQL 8, InnoDB, `utf8mb4`):

| Columna | Tipo | Notas |
|---|---|---|
| `Id` | `char(36)` | PK. GUID generado por la API (`Guid.NewGuid()`), no autoincremental |
| `Telefono` | `varchar(20)` | Obligatorio. Formato E.164 (p. ej. `+573001112233`) |
| `Texto` | `varchar(1000)` | Obligatorio. Contenido del mensaje |
| `Estado` | `varchar(20)` | `Pendiente`, `Enviado` o `Error` (enum `EstadoMensaje` guardado como texto) |
| `CreadoEn` | `datetime(6)` | UTC. Se asigna al encolar |
| `EnviadoEn` | `datetime(6)` | UTC, nullable. Se asigna cuando el envío es exitoso |

- Entidad: `MensajeCola` (`src/TorreNotificaciones.Core/Modelos/MensajeCola.cs`).
- Transiciones de estado: `Pendiente` → `Enviado` (envío exitoso) o
  `Pendiente` → `Error` (fallo). Un mensaje en `Error` no se vuelve a procesar.
- No hay más tablas de negocio. La auditoría y las plantillas de WhatsApp no
  hacen parte de este repositorio.
- No hay relaciones foráneas: `ColaMensajes` es una tabla independiente.

## 5. API HTTP

Base local: `http://localhost:8080`.

| Método y ruta | Qué hace | Respuestas |
|---|---|---|
| `GET /health` | Verifica que la API pueda conectarse a MySQL | `200 { "estado": "ok" }` o `503` |
| `POST /api/mensajes` | Encola un mensaje | `201` con `{ id, estado }`, `400` si falta teléfono o texto |
| `GET /api/mensajes/{id}` | Consulta un mensaje por su GUID | `200` con el detalle o `404` |

### `POST /api/mensajes`

```json
{
  "telefono": "+573001112233",
  "texto": "Tu código de verificación es 482913"
}
```

Respuesta `201 Created`:

```json
{
  "id": "bcca9a61-797e-417a-af00-786d32d02406",
  "estado": "Pendiente"
}
```

- El cuerpo se deserializa a `CrearMensajeRequest(Telefono, Texto)`.
- Si `telefono` o `texto` vienen vacíos o nulos: `400 { "error": "telefono y texto son obligatorios" }`.
- El `Id` lo genera la API con `Guid.NewGuid()`; `CreadoEn` es `DateTimeOffset.UtcNow`.
- Devuelve la cabecera `Location: /api/mensajes/{id}`.
- No hay autenticación en este repositorio; en producción está detrás del gateway.

### `GET /api/mensajes/{id}`

Devuelve `{ id, telefono, texto, estado, creadoEn, enviadoEn }` o `404`.
Usa `AsNoTracking()` porque es solo lectura.

## 6. Worker y job de envío

- Proyecto `TorreNotificaciones.Worker`: host de .NET con Quartz y
  `AddQuartzHostedService`.
- Registro del job (`Program.cs`):

```csharp
q.ScheduleJob<EnvioMensajesJob>(trigger => trigger
    .WithIdentity("envio-mensajes", "notificaciones")
    .WithSimpleSchedule(schedule => schedule
        .WithIntervalInSeconds(10)
        .RepeatForever()));
```

- `EnvioMensajesJob` está decorado con `[DisallowConcurrentExecution]`.
- `TamanoLote` es una constante privada de `EnvioMensajesJob` con valor `50`.
- En cada ejecución el job:
  1. Consulta `ColaMensajes` con `Estado == Pendiente`, ordena por `CreadoEn`
     y toma 50 (`Take(TamanoLote)`).
  2. Si no hay pendientes, registra "No hay mensajes pendientes." y termina.
  3. Recorre los mensajes **uno por uno**: llama a `IMetaWhatsAppClient.EnviarAsync`.
  4. Si el envío es exitoso: `Estado = Enviado`, `EnviadoEn = UtcNow`.
  5. Si lanza excepción: `Estado = Error` y registra el warning con el id.
  6. Guarda con `SaveChangesAsync` después de cada mensaje.
  7. Registra el resumen: "Corrida del job: {enviados} enviados, {fallidos}
     fallidos, {pendientes} pendientes en total".
- El `DbContext` y el job se resuelven por ejecución (scope de DI); el
  cliente de Meta es singleton.
- Al arrancar, la API y el worker ejecutan `DatabaseBootstrapper.InicializarAsync`
  (aplica migraciones y siembra si la tabla está vacía).

## 7. Integración con Meta (WhatsApp Cloud API)

El envío real se hace contra la API de Meta (`POST /messages`). En este
repositorio el proveedor está simulado en `SimulatedMetaWhatsAppClient` (no se
hacen llamadas reales ni se requieren credenciales):

- Latencia simulada: 200–300 ms por envío (~250 ms en promedio).
- Fallos simulados: 3 % de los envíos lanzan `HttpRequestException` (503).
- Límite simulado: el cliente lanza `MetaRateLimitException` (equivalente a un
  429) cuando se supera el límite de envíos por segundo.

Condiciones del proveedor:

- **Límite de velocidad:** el anexo comercial vigente desde 2024 fija
  **1 mensaje por segundo por número de teléfono**. Por eso el job envía de a
  uno y no se recomienda paralelizar envíos sobre el mismo número. Si se
  necesita más capacidad, se solicita un número adicional.
- **Idempotencia:** Meta no deduplica. Cada solicitud aceptada se envía; los
  reintentos son responsabilidad de la Torre.
- **Errores transitorios:** 5xx y timeouts. Errores permanentes: número
  inválido o plantilla no aprobada.
- La configuración real (token y phone number id) va por variables de entorno
  y no está en este repositorio.

## 8. Capacidad y dimensionamiento

Revisión de capacidad de agosto de 2025:

- Tráfico observado: **~8.000 mensajes por día** (≈ 0,1 msg/s en promedio).
- Picos suaves de 1–2 msg/s entre 8:00 y 9:00 a.m. y entre 6:00 y 7:00 p.m.
- El job toma 50 mensajes cada 10 s (capacidad teórica muy superior a la
  demanda de agosto). No se requiere concurrencia ni infraestructura extra.
- Si el tráfico crece de forma sostenida, el primer paso es revisar el plan
  con Arquitectura y solicitar un segundo número de WhatsApp.

## 9. Base de datos, índices y migraciones

- EF Core + Pomelo MySQL. Migraciones en
  `src/TorreNotificaciones.Core/Migrations/`.
- Fábrica de diseño: `TorreDbContextFactory` (conexión local
  `localhost:3307`); la usan las herramientas de `dotnet ef`.
- Comandos:

```bash
dotnet tool restore
dotnet ef migrations add NombreDeLaMigracion --project src/TorreNotificaciones.Core --output-dir Migrations
dotnet ef migrations list --project src/TorreNotificaciones.Core
```

- `DatabaseBootstrapper` aplica las migraciones pendientes al arrancar la API
  o el worker. Usa `GET_LOCK('torre_notificaciones_init', 60)` para que ambos
  procesos no inicialicen al mismo tiempo.
- Si `ColaMensajes` está vacía, siembra 50.000 filas de ejemplo: 45.000
  `Enviado`, 2.500 `Error` y 2.500 `Pendiente`.
- **Índices:** en la revisión de agosto de 2025 se evaluó agregar índices
  adicionales sobre `ColaMensajes` y se decidió no hacerlo; con el volumen de
  entonces (~40.000 filas) el costo de escritura no se justificaba. La tabla
  solo tiene la clave primaria por `Id`.
- Cualquier índice nuevo debe ir por migración de EF Core; no se modifican
  tablas a mano.

## 10. Cómo ejecutar en local

Requisitos: Docker Desktop con Docker Compose. Opcional: .NET 8 SDK para
correr pruebas por fuera de Docker.

```bash
docker compose up --build
```

| Servicio | Detalle |
|---|---|
| `db` | MySQL 8.4 en `localhost:3307` (contenedor `3306`). Base `torre_notificaciones`, usuario `torre` / `torre_pass`, root `root_pass`. Volumen `mysql-datos`. Healthcheck con `mysqladmin ping`. |
| `api` | ASP.NET Core en `http://localhost:8080`. Espera a que `db` esté healthy. |
| `worker` | Host de Quartz. Se conecta a `db` y corre el job cada 10 s. |

- Logs del worker: `docker compose logs -f worker`.
- La primera vez descarga imágenes, compila la solución, aplica migraciones y
  siembra los datos de ejemplo (puede tardar uno o dos minutos).
- Detener: `docker compose down`. Borrar datos y volver a sembrar:
  `docker compose down -v`.
- Correr la API o el worker por fuera de Docker usa `appsettings.json`
  (conexión a `localhost:3307`).
- Pruebas: `dotnet test` (necesita .NET 8 SDK; no necesita MySQL).

## 11. Pruebas

- Proyecto `src/TorreNotificaciones.Tests/` con xUnit 2.5.3.
- Cobertura actual: un único test unitario
  (`MensajeColaTests.MensajeNuevo_SeCreaEnEstadoPendiente`).
- No hay pruebas de integración del job ni de la API; cualquier cambio en el
  job debería agregar pruebas.
- Convención de nombres: `Metodo_Escenario_ResultadoEsperado`.
- Las pruebas unitarias no deben depender de MySQL real.

## 12. Configuración y variables de entorno

| Variable | Dónde se usa | Valor en Docker Compose |
|---|---|---|
| `ConnectionStrings__Default` | API y worker | `Server=db;Port=3306;Database=torre_notificaciones;User=torre;Password=torre_pass;` |
| `ASPNETCORE_URLS` | API | `http://+:8080` |
| `Logging__LogLevel__Default` | API y worker | `Information` |

- `src/TorreNotificaciones.Api/appsettings.json` y
  `src/TorreNotificaciones.Worker/appsettings.json` traen la conexión local
  (`localhost:3307`).
- No hay archivo `.env`; los valores de desarrollo están en `docker-compose.yml`.

## 13. Convenciones de código y Git

- .NET 8, C# con `Nullable` e `ImplicitUsings` habilitados; namespaces con
  alcance de archivo.
- DTOs con `record` (`CrearMensajeRequest`); entidades con clases POCO.
- Métodos asíncronos con sufijo `Async` y `CancellationToken` cuando aplique.
- EF Core: `AsNoTracking()` en consultas de solo lectura; las entidades que se
  van a modificar sí deben ir rastreadas.
- Fechas siempre en UTC; en base de datos se guardan como `datetime(6)`.
- Commits con prefijo `feat:`, `fix:`, `perf:`, `docs:` o `chore:`; en
  imperativo y en español.
- Ramas: `feature/...`, `fix/...`; se integran a `main` por Pull Request con
  squash merge.
- PRs pequeños (idealmente < 400 líneas), con descripción de qué cambia, por
  qué y cómo se probó.
- No agregar paquetes NuGet nuevos sin justificarlo en el PR.
- No dejar credenciales ni cadenas de producción en el repositorio.

## 14. Observabilidad y runbook

**Logs**

- `docker compose logs -f api` y `docker compose logs -f worker`.
- El job registra un resumen por corrida y un warning por cada mensaje que
  falla (incluye el id del mensaje, no el teléfono ni el texto).
- No hay APM propio ni métricas Prometheus/OpenTelemetry en este repositorio;
  las métricas de operación viven en `contexto/metricas-operacion.md`.

**Runbook**

- **La cola no baja o hay mensajes demorados:** revisar primero el estado del
  proveedor (latencia y errores) y luego los logs del worker. La base de datos
  no ha sido históricamente el cuello de botella.
- **Pico de tráfico:** para duplicar la capacidad de envío se puede escalar
  el worker con `docker compose up -d --scale worker=2`. Es seguro porque cada
  worker hace su propia consulta de pendientes y toma un lote distinto.
- **El worker no arranca:** `docker compose ps` y `docker compose logs worker`;
  confirmar que `db` esté healthy.
- **Reinicio completo:** `docker compose down && docker compose up -d`.
- **Datos corruptos en local:** `docker compose down -v` y volver a levantar.

**Equipo**

- 4 personas: 2 backend, 1 QA, 1 líder técnico. No hay equipo de plataforma.
- Canal interno: `#torre-notificaciones`.

## 15. Seguridad y datos personales

- `Telefono` y `Texto` son datos personales: no escribirlos en logs de
  aplicación, consola ni respuestas de error.
- No agregar llamadas salientes a servicios externos distintos de Meta.
- El cliente simulado no hace llamadas reales; no reemplazarlo por llamadas
  reales dentro de pruebas o desarrollo local.
- Los secretos van por variables de entorno; nunca en el código.
- En producción la API está detrás del gateway de la compañía; este
  repositorio no implementa autenticación.

## 16. Deuda técnica conocida

- **Sin reintentos automáticos:** si Meta falla, el mensaje queda en `Error` y
  no se vuelve a intentar.
- **Sin idempotencia en el POST:** cada solicitud crea un mensaje nuevo. Los
  reportes de duplicados de 2024 se cerraron como reintentos manuales del
  cliente, no como un bug de la Torre.
- **Tamaño de lote e intervalo fijos en código:** `TamanoLote = 50` y 10 s.
- **Una sola instancia del worker:** no hay coordinación entre instancias.
- **Sin pruebas de integración del job ni de la API.**
- **Sin observabilidad propia:** solo logs y el tablero de Operación.
- **Sin estados intermedios:** solo `Pendiente`, `Enviado` y `Error`.

## 17. Roadmap

- **Q4-2025:** migración a una arquitectura orientada a eventos con Kafka,
  aprobada por Arquitectura. Por eso no se recomienda invertir tiempo en
  optimizar el job actual: los cambios grandes irían en ese frente.
- **Q1-2026:** idempotencia extremo a extremo y política de reintentos.
- **Q2-2026:** tablero de métricas en Grafana y alertas.
- **Q3-2026:** soporte de plantillas de WhatsApp y ventana de 24 horas.

## 18. Glosario

| Término | Significado |
|---|---|
| Guía | Documento de envío de Interrapidísimo |
| Mensaje | Fila en `ColaMensajes` que se quiere enviar por WhatsApp |
| Cola | Tabla `ColaMensajes` con los mensajes en estado `Pendiente` |
| Lote | Conjunto de mensajes que toma una corrida del job (50 en la revisión de agosto) |
| Proveedor | Meta WhatsApp Cloud API; en este repo, su simulador |
| Pico | Franja de mayor tráfico del día |
| SLA | Acuerdo de nivel de servicio con el cliente (`contexto/acuerdo-servicio.md`) |
| Encolar | Insertar un mensaje `Pendiente` en `ColaMensajes` |

## 19. Preguntas frecuentes

- **¿Cómo pruebo un envío de punta a punta?** Haz un `POST /api/mensajes`,
  espera a la siguiente corrida del worker (10 s) y consulta
  `GET /api/mensajes/{id}`.
- **¿La API es idempotente?** No; cada POST crea un mensaje nuevo.
- **¿Cómo agrego un campo o un índice?** Con una migración de EF Core; no
  editar la base a mano.
- **¿Cómo escalo el worker?** Con `docker compose up -d --scale worker=2`
  (ver Runbook).
- **¿Dónde veo las métricas?** En `contexto/metricas-operacion.md`.
- **¿Puedo usar el cliente real de Meta?** No en este repositorio; el cliente
  simulado es suficiente para desarrollar y probar.
