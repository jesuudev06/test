# Arquitectura orientada a eventos — Torre de Notificaciones

PR-101 reemplaza el worker de Quartz por una arquitectura orientada a eventos:

```
Cliente -> API -> MySQL (ColaMensajes)
                 \
                  -> Kafka (topico mensajes-encolados) -> Dispatcher (x3) -> Meta
                                                              |
                                                            Redis (locks)
```

## Componentes

- **API**: guarda el mensaje en `ColaMensajes` y publica `MensajeEncolado` en Kafka.
- **Kafka**: bus de eventos con retención de 7 días; permite agregar consumidores sin tocar la API.
- **Dispatcher**: microservicio sin estado que consume del tópico, envía a Meta y
  actualiza el estado. Se escala horizontalmente (3 réplicas en Docker Compose,
  3 a 30 en Kubernetes con HPA).
- **Redis**: locks distribuidos por mensaje (`lock:mensaje:{id}`) para evitar
  procesar dos veces el mismo evento.

## Beneficios

- Desacoplamiento total entre la API y el envío.
- Escala a millones de mensajes por día.
- Reintentos y reprocesamiento gratis gracias a la retención de Kafka.
- Es el estándar de la industria para sistemas de mensajería.

## Despliegue

- Local: `docker compose up --build` levanta MySQL, Kafka, Redis, API y Dispatcher.
- Producción: ver `k8s/` (namespace, StatefulSet de Kafka, Redis, API y Dispatcher con HPA).
