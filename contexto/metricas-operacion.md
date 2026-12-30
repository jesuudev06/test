# Métricas y reportes (extracto, 14–28 dic)

## Tráfico
- Mensajes recibidos por día: ~200.000.
- Promedio: ~2,3 mensajes por segundo.
- Pico: 12 mensajes por segundo entre las 10:00 y las 10:15 a.m.
- Segundo pico: ~6 mensajes por segundo entre las 6:00 y las 6:30 p.m.

## Cola
- Pendientes: máximo 7.700 (28-dic, 10:20 a.m.); mínimo 150 (madrugada).

## Tiempos (APM)
- Tiempo medio desde encolado hasta envío: 12 s fuera de pico;
  11 min en el pico de la mañana.

## Errores
- Envíos fallidos: 2 % en un día normal; 4 % en el pico.

## Base de datos (MySQL, 4 vCPU / 8 GB)
- Filas en ColaMensajes: 3,0 millones.
- CPU: 22 % promedio; se registran picos de 90–96 % durante todo el día.

## Job de envío
- Se ejecuta cada 10 segundos.
- Procesa 50 mensajes por corrida.
- Duración por corrida: ~12,5 s.

## Proveedor (Meta, simulado)
- Latencia de cada envío: 250 ms en promedio; algunos hasta 600 ms.
- Fallos del proveedor: 3 %.

## Duplicados (reportes de soporte)
- 4 de cada 1.000 mensajes en operación normal.
- 58 de cada 1.000 la semana del 8–14 dic (dos réplicas del worker).
