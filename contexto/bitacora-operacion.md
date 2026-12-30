# Bitácora de operación (extracto)

- **8-dic:** Se levantó una segunda réplica del worker para atender el pico
  de diciembre (`docker compose up --scale worker=2`).
- **9–14-dic:** Aumentaron los reportes de mensajes duplicados.
- **15-dic:** Se dejó nuevamente una sola réplica del worker y se anotó
  "cuidado con escalar el worker".
- **Equipo:** 4 personas (2 backend, 1 QA, 1 líder técnico). No hay equipo
  de plataforma.
- **Infraestructura:** un servidor para API + worker y MySQL en otro; no hay
  presupuesto nuevo aprobado para este trimestre.
- **Histórico:** el desarrollador que creó la torre salió de la compañía en
  noviembre.
