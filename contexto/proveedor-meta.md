# Proveedor: Meta WhatsApp Cloud API (extracto del contrato vigente)

- Envío de mensajes de texto por WhatsApp: `POST /messages`.
- **Límite de velocidad:** 20 mensajes por segundo por número de teléfono.
  Si se supera, la API responde **429 Too Many Requests** con el encabezado
  `Retry-After` (en segundos).
- Latencia típica del proveedor: 250 ms; algunos envíos hasta 600 ms.
- **Idempotencia:** la API no deduplica envíos; cada solicitud aceptada se
  envía. Los reintentos deben manejarse del lado de la Torre.
- Errores transitorios: respuestas 5xx y timeouts.
- En este proyecto el proveedor está simulado en
  `SimulatedMetaWhatsAppClient` (no se hacen llamadas reales).
