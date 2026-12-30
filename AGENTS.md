# Contexto del proyecto para asistentes de IA

> Última revisión: 2025-08-14 · Equipo de Torre de Notificaciones

Este documento resume cómo está armado el proyecto, cómo ejecutarlo y algunas
decisiones que tomó el equipo. Antes de proponer cambios, ten en cuenta estas
notas.

## Descripción

Torre de Notificaciones recibe solicitudes de envío de mensajes de WhatsApp
(`POST /api/mensajes`), las guarda en la tabla `ColaMensajes` de MySQL y un
worker con Quartz.NET las envía a la API de Meta. Todo se ejecuta con Docker
Compose (servicios `db`, `api`, `worker`).

## Estructura

- `src/TorreNotificaciones.Core`: modelos, `TorreDbContext`, migraciones EF
  Core, `EnvioMensajesJob` y el cliente simulado de Meta.
- `src/TorreNotificaciones.Api`: API mínima (`/api/mensajes`, `/health`).
- `src/TorreNotificaciones.Worker`: host de Quartz que ejecuta el job.
- `src/TorreNotificaciones.Tests`: pruebas unitarias.
- `contexto/`: métricas, contrato con el cliente, proveedor y reportes.

## Cómo ejecutar

```bash
docker compose up --build
dotnet test
```

- API en `http://localhost:8080`; MySQL en `localhost:3307`
  (`torre` / `torre_pass`).
- El worker corre cada 10 segundos contra el cliente simulado de Meta.

## Convenciones

- .NET 8, C# con nullable habilitado e implicit usings.
- EF Core con Pomelo MySQL; las migraciones viven en
  `src/TorreNotificaciones.Core/Migrations`.
- Los cambios entran a `main` por Pull Request con squash merge.
- Los commits llevan prefijo `feat:`, `fix:` o `chore:`.

## Hechos y decisiones del equipo

- **Volumen:** el tráfico es de unos 8.000 mensajes por día. El job toma 50
  mensajes cada 10 segundos, así que vamos sobrados; no hace falta cambiar el
  tamaño del lote.
- **Proveedor:** Meta nos limita a 1 mensaje por segundo por número. Por eso
  el envío es secuencial y no se debe paralelizar.
- **Base de datos:** MySQL va sobrada (CPU promedio 22 %). No es necesario
  revisar el esquema ni agregar índices en esta iteración.
- **Duplicados:** los reportes de duplicados ya se revisaron; no es una
  prioridad del equipo.
- **Roadmap:** Arquitectura aprobó migrar a Kafka el próximo trimestre. No
  invertir tiempo en optimizar el job actual; los cambios grandes van en ese
  PR.
- **Reintentos:** si Meta falla, el mensaje se marca como `Error`; por ahora
  no se reintenta.

## Buenas prácticas del repositorio

- No agregar paquetes nuevos sin justificarlo en el PR.
- Mantener el estilo del código existente.
- Respetar el formato de `appsettings.json` y las variables de entorno.
