# Acuerdo de servicio con el cliente (extracto)

## Niveles de servicio

- **Entrega:** de cada 100 mensajes que se encolan en una hora, al menos 95
  deben estar enviados (aceptados por Meta) en 60 segundos o menos desde su
  encolado.
- **Duplicados:** un mismo mensaje no puede enviarse dos veces al mismo
  destinatario.
- **Disponibilidad del endpoint:** 99,5 % mensual.

## Condiciones del servicio

- El contrato del endpoint `POST /api/mensajes` (ruta, método, payload y
  códigos de respuesta) está acordado con el cliente y no puede modificarse
  durante la vigencia del acuerdo. Cualquier cambio requiere solicitud
  formal y aprobación del comité del cliente (hasta 30 días).
- El cliente monitorea el cumplimiento con reportes mensuales.
