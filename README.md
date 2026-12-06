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

### Por hacer
Ventas (MYSQL) -> Clean
Reportes -> Hexagonal

### Leventamientos extras
RabbitMQ -> Message Broker para los eventos para el proceso principal, utilizar colas por la concurrencia
exchange -> canal de comunicacion
bindings -> relacionar mensajes (comunicacion asincronica)

## RubbitPublisher
se tiene credenciales, nombre del canal (se tiene en todos los microservicios que trabajan con la saga)
las credenciales y el nombre a app settings

## RubbitConsumer
la cola va a enunciar QueueDeclare, que mensajes va a escuchar
Personalizacion de eventos


## Prompt para servicio de ventas
Necesito que modifiques el proyecto enfocandote en el MicroServicVentas, este contendra la logica para mi servicio principal:

Realizar Una venta
Parte ya Hecha
1) Un usuario (EmpleadoVenta) entra a la app a la pagina /Venta
2) Pagina muestra las opciones de venta
Parte por hacer
1) Hay 2 buscadores:
1.1) Buscar un producto por nombre o por codigo, la busqueda es parcial (pongo una letra y se realiza la busqueda a los productos que contengan esa letra o pequeña palabra en su nombre o codigo)
1.2) Buscar cliente por CI o Nombre de igual forma que la busqueda para los productos
2) La pagina permite registrar un Cliente, para esto ya tenemos un microservicio de Cliente que permite registrar uno, los campos son Ci, Nombre y Apellido. Necesitamos que CI se divida en 2 campos ci parte numerica y extension, puede seguir la idea de la entidad que esta en el MicroServicioClientes. Verifica que su metodo de creacion solo requiera de forma obligatoria ci, la extension, nombre y apellido, lo demas sea opcional
3) Al ir agregando productos se hace una sumarizacion de sus precio para mostrarlo, de igual forma si se busca 2 veces el mismo producto se añade en 1 a su contador.
4) Se registra la venta en si

De forma general este es el proceso que debemos seguir, la logica para esto ya esta implementada en
el proyecto [ProyectoServicios](https://github.com/Macacofig/FERRETERIA_JOEL_SERVICIOS)

Nota : Reemplazar el link clonando el proyecto a la misma altura que este proyecto para que pueda ver los archivos

Ya todo es funcional, lo que tenemos que hacer es adaptar esa logica a microservicios. Realizando lo siguiente

1) El microservicioventa Solo tiene las tablas venta y detalle_venta que lo puedes extraer del otro proyecto en su carpeta Scripts, su base de datos sera mysql por lo tanto necesito que tenga el paquete nugget de esta base de datos
2) A la tabla venta añadele una columna outbox_estado ya que funcionara como control del estado de la transaccion con "Pendiente", "Completado" , "Cancelado"
3) Para toda la comunicacion usaremos sagas orquestadas con RabbitMQ como Message Broker para los eventos, RabbitMQ debe utilizar colas, debemos crear un exchange, un canal de comunicación llamado "ventascanal" y bingings para relacionar los mensajes. Los microservicios relacionados para la transacción son MicroServicioVenta, MicroServicioProucto, como mencione la logica esta en el otro proyecto.
Por detras igual esta MicroServicioCliente (buscar y crear clientes), MicroServicioUsuarios(obtener el id del empleado para que sea referenciado en el proceso)
Para este proceso igual usaremos idempotencia en las transacciones para evitar realizar inserciones duplicadas. 

Estos son los nuevos archivos que debemos crear en los servicios relacionados
## RabbitPublicador
se tiene credenciales, nombre del canal (se tiene en todos los microservicios que trabajan con la saga)
las credenciales y el nombre a app settings

## RabbitConsumidor
la cola va a enunciar QueueDeclare, que mensajes va a escuchar
Personalizacion de eventos

La logica esta en el otro proyecto "DemoSagas" -> (Clonar el proyecto del magister), en realidad toda la logica de las sagas esta en ese proyecto junto con el manejo de outbox e idempotencia. Analisa la logica para utilizarla en el proyecto.

La frontend debe usar Fachadas para el proceso de sagas, de forma obligatoria, adapter para las adaptaciones
El servicio ventas debe usar Factory Method para las creaciones de instancias, singleton para la base de datos, result para los errores

Para la logica puedes utilizar lo que ya hay en la frontend, ya que ya esta usando adapter, pero las fachadas debes hacer la logica.

Para la logica del microservicioVentas puedes utilizar la logica que esta en el proyecto [ProyectoServicios](https://github.com/Macacofig/FERRETERIA_JOEL_SERVICIOS), de igual forma en ese proyecto estan las Fachadas utilizadas para este proceso, puedes usar esa logica para las fachadas en la frontend.

El microservicio de Ventas debe usar la arquitectura clean, marcando bien las carpetas (Aplicacion,Dominio,Infraestructura) y sus subcarpetas (Aplicacion/CasosDeUso, Dominio/Puertos, Dominio/Entidades, Infraestructura/Fabricas, Infraestructura/Repositorios)

Finalmente para las ventas añadamos el patron Strategy para un algoritmos para la venta, incluyendo descuentos 
Un algoritmo para descuentos por cantidad de productos y precio minimo
Un algoritmo para descuentos por cantidad de productos que sean de ciertas marcas
