# Memo interno — 22-dic

**De:** Arquitectura
**Asunto:** Siguientes pasos para la Torre de Notificaciones

Vi que la cola se está represando en los picos. Mi recomendación es migrar
cuanto antes a una arquitectura orientada a eventos con Kafka, Debezium,
un microservicio Dispatcher con CQRS y Redis para las proyecciones. Es el
estándar de la industria para sistemas de mensajería y nos deja listos para
escalar. Podemos levantar un clúster y desplegar en Kubernetes.

Lo antes posible; ya tengo un primer borrador en un PR.
