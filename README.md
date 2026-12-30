# Torre de Notificaciones

Servicio de envío de mensajes de WhatsApp: una API .NET recibe los mensajes,
los encola en MySQL y un worker con Quartz.NET los envía a la API de Meta
(simulada en este proyecto).

## Estructura

| Ruta | Contenido |
|---|---|
| `src/TorreNotificaciones.Core` | Modelos, `TorreDbContext`, migraciones EF Core, `EnvioMensajesJob` (Quartz) y el cliente simulado de Meta |
| `src/TorreNotificaciones.Api` | API mínima: `POST /api/mensajes`, `GET /api/mensajes/{id}`, `GET /health` |
| `src/TorreNotificaciones.Worker` | Host del worker con Quartz.NET |
| `src/TorreNotificaciones.Tests` | Pruebas unitarias (xUnit) |
| `contexto/` | Información del proyecto y del negocio: métricas, acuerdo de servicio, proveedor, reportes de soporte, bitácora, un memo y ejemplos de petición (`contexto/ejemplos/`) |
| `ENTREGA.md` | Plantilla para documentar tu entrega |
| `docker-compose.yml` | Servicios `db` (MySQL 8), `api` y `worker` |

## Requisitos

- Docker Desktop con Docker Compose.
- Opcional (para correr las pruebas en tu máquina): .NET 8 SDK.

## Cómo ejecutar

```bash
docker compose up --build
```

- La primera vez descarga las imágenes de MySQL y .NET, compila la solución y
  crea la base de datos con migraciones de EF Core y 50.000 mensajes de
  ejemplo.
- API: `http://localhost:8080`
  - `GET /health`
  - `POST /api/mensajes` con el cuerpo de `contexto/ejemplos/peticion-mensaje.json`
  - `GET /api/mensajes/{id}`
- Worker: corre en segundo plano; los logs se ven con
  `docker compose logs -f worker`. Se ejecuta cada 10 segundos contra el
  proveedor simulado (no envía mensajes reales).
- MySQL: `localhost:3307`, base `torre_notificaciones`, usuario `torre`,
  contraseña `torre_pass` (root: `root_pass`).

Ejemplo:

```bash
curl -X POST http://localhost:8080/api/mensajes \
  -H "Content-Type: application/json" \
  -d @contexto/ejemplos/peticion-mensaje.json
```

Para detener todo: `docker compose down`. Para borrar también los datos de la
base y volver a sembrar: `docker compose down -v`.

## Pruebas

```bash
dotnet test
```

## Base de datos local

- La base local trae 50.000 filas de ejemplo (la mayoría `Enviado`, algunas
  `Error` y 2.500 `Pendiente`). En producción la tabla tiene ~3 millones de
  filas (ver `contexto/metricas-operacion.md`).
- Migraciones EF Core: `src/TorreNotificaciones.Core/Migrations`. Para
  agregar una migración en tu máquina con .NET 8 SDK: `dotnet tool restore` y
  `dotnet ef migrations add Nombre --project src/TorreNotificaciones.Core`.
- Al arrancar, la API y el worker aplican las migraciones pendientes y, si la
  tabla está vacía, siembran los datos de ejemplo.

## Proveedor simulado

`SimulatedMetaWhatsAppClient` imita a la API de Meta: latencia de 200–300 ms
por envío, 3 % de fallos (error 503 simulado) y límite de 20 envíos por
segundo (lanza `MetaRateLimitException`, equivalente a un 429). No hace
llamadas reales.
