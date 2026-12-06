## SAGAS
Usar sagas orquestadas para el proceso principal -> comunicacion sincrona
hay que documentar de como se hace el flujo (que microservicios se consumen,que mensajes, como estan documentados)
## Patrones de Diseño Obligatorios
Strategy -> Descuentos (por cantidad, por categoria)
Factory Method -> Cada Microservicio
Fachada -> Proceso principal (ventas)(frontend para las sagas), reportes (microservicio reportes)
Singleton -> Para las bases de datos
Adapter -> Frontend (modificacion de respuesta de los microservicios)
Result -> Mostrado de erores

## Opcionales pero que se prefiere agregar
Circuit Breaker, Timeout, Retry -> Servicio de reportes
Idempotencia -> Para controlar el proceso del proceso principal, asignar una clave al mensaje para no duplicacion que enviamos antes de la transaccion
Outbox -> Estado "Pendiente" la transaccion, cuando se cumple la respuesta, pasa a un "Completado", pero si no hubo respuesta "Cancelado", se tiene que tener historial -> Columna Estado_OutBox

## MicroServicios

### Hechos
Proveedores (MONGO) -> Clean
Clientes (POSTGRESS) -> Hexagonal
Productos, Categorias, Marcas (MYSQL) -> Hexagonal
Usuarios (MYSQL) -> Hexagonal

### Por hacer
Ventas (MYSQL) -> Clean
Reportes -> Hexagonal

### Leventamientos extras
Frontend 
Api-Gateway
RabbitMQ -> Message Broker para los eventos para el proceso principal, utilizar colas por la concurrencia
exchange -> canal de comunicacion
bindings -> relacionar mensajes (comunicacion asincronica)

keyCloak

### Consejos
* Todo en español
* Optimizar los scripts


## RubbitPublisher
se tiene credenciales, nombre del canal (se tiene en todos los microservicios que trabajan con la saga)

las credenciales y el nombre a app settings

## RubbitConsumer
la cola va a enunciar QueueDeclare, que mensajes va a escuchar

Personalizacion de eventos
