## Prueba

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

# Instrucciones adicionales y precisiones para la implementación del MicroServicioVenta

## 1. Reutilización obligatoria de la lógica existente

Antes de desarrollar o modificar cualquier funcionalidad, debes analizar detalladamente el proyecto:

**FERRETERIA_JOEL_SERVICIOS**

especificamente la Frontend o FERRETERIA_Web, Scripts, y ServicioVentas
Este proyecto contiene la implementación funcional del proceso de ventas, incluyendo:

- Registro de ventas.
- Búsqueda de productos y clientes.
- Administración temporal de productos antes de registrar una venta.
- Modificación de cantidades.
- Eliminación de productos de una venta temporal.
- Sumatorias y cálculos de importes.
- Confirmación antes de registrar una venta.
- Consulta de ventas registradas.
- Visualización de detalles de una venta.
- Anulación de ventas.
- Actualización y restauración de stock.
- Fachadas utilizadas para coordinar las operaciones.

**IMPORTANTE:** Toda esta lógica ya funciona correctamente en el proyecto original.

Por tanto, no debes implementar nuevamente estas funcionalidades desde cero ni crear comportamientos diferentes a los existentes.

Debes estudiar los archivos correspondientes, identificar cómo están implementadas las funcionalidades y adaptar su lógica al proyecto actual, conservando el comportamiento funcional y modificando únicamente lo necesario para trabajar con microservicios, comunicación asíncrona y Sagas orquestadas.

También debes analizar el proyecto DemoSagas, que contiene la lógica de referencia para la implementación de Sagas, RabbitMQ, Outbox e Idempotencia.

## 2. Interfaz de registro de ventas

La interfaz principal se encuentra en la página `/Venta`.

Ya existe una parte implementada. Debes conservarla y completar las funcionalidades pendientes utilizando como referencia la interfaz y lógica del proyecto FERRETERIA_JOEL_SERVICIOS.

### 2.1. Buscador de productos

- Buscar productos por nombre o código.
- La búsqueda debe ser parcial.
- Mostrar los productos que coincidan con el texto introducido.
- Permitir seleccionar un producto para agregarlo a la venta.

### 2.2. Buscador de clientes

- Buscar clientes por CI o nombre.
- La búsqueda debe ser parcial.
- Mostrar los clientes encontrados.
- Permitir seleccionar un cliente para asociarlo a la venta.

### 2.3. Registro de clientes

Cuando el cliente no exista, debe poder abrirse la interfaz de registro de clientes desde la página de ventas.

Utilizar el MicroServicioCliente existente.

La CI debe dividirse en dos campos:
- CI numérica.
- Extensión de tipo texto.

Los campos obligatorios deben ser CI, extensión, nombre y apellido. Los demás deben ser opcionales, adaptar la funcion si es necesario.

Adaptar la implementación a la estructura de la entidad Cliente existente.

### 2.4. Administración temporal de productos

Esta funcionalidad ya está implementada en FERRETERIA_JOEL_SERVICIOS.

Debes copiar y adaptar su lógica al proyecto actual.

La interfaz debe permitir:

- Agregar productos a la venta temporal.
- Modificar las cantidades de los productos agregados.
- Eliminar productos de la venta temporal.
- Agregar varias unidades de un mismo producto.
- Si se agrega nuevamente un producto que ya está en la lista, incrementar su cantidad en lugar de crear una fila duplicada.
- Actualizar automáticamente los importes cuando se modifica una cantidad.
- Actualizar el total general de la venta.

La lista de productos debe mantenerse temporalmente en el frontend o en el mecanismo que utilice la implementación original, sin registrar todavía una venta en la base de datos.

No debes descontar stock por agregar, modificar o eliminar productos de la lista temporal.

El stock solamente debe modificarse cuando se ejecute el proceso de registro de venta mediante la saga correspondiente.

### 2.5. Sumatorias y confirmación

Copiar y adaptar la lógica de sumatorias y confirmación que ya existe en FERRETERIA_JOEL_SERVICIOS.

Antes de registrar una venta, debe mostrarse un mensaje de confirmación con:

- Cliente seleccionado.
- Productos agregados.
- Cantidades.
- Precios unitarios.
- Importes por producto.
- Descuentos aplicados.
- Total de la venta.

Solamente cuando el usuario confirme se debe iniciar el proceso de registro de la venta.

Si cancela la confirmación, no debe ejecutarse ninguna operación de persistencia ni actualización de stock.

## 3. Consulta de ventas registradas

Esta funcionalidad también está implementada en FERRETERIA_JOEL_SERVICIOS.

Debes identificar cómo se realiza la consulta y copiar su lógica de presentación, adaptando las llamadas al MicroServicioVenta.

La interfaz debe:

- Mostrar las ventas registradas.
- Presentar información general de cada venta.
- Permitir actualizar o refrescar los resultados.
- Mostrar un registro por transacción.
- Respetar el formato y comportamiento de la interfaz original.

No debes desarrollar una interfaz diferente si la existente ya cumple con estos requisitos.

## 4. Visualización de detalles de una venta

Copiar y adaptar la lógica existente para consultar los detalles de una venta.

Cuando el usuario seleccione una venta del listado:

- Abrir un modal.
- Mostrar los datos generales de la venta.
- Mostrar el cliente asociado.
- Mostrar el empleado que realizó la operación.
- Mostrar todos los productos.
- Mostrar las cantidades.
- Mostrar los precios unitarios.
- Mostrar los importes.
- Mostrar los descuentos y el total.

El modal debe funcionar en modo de solo lectura.

La información debe obtenerse desde los microservicios correspondientes, respetando la separación de responsabilidades.

## 5. Arquitectura de fachadas del proceso de ventas

Esta es una parte fundamental de la implementación.

En FERRETERIA_JOEL_SERVICIOS ya existen las fachadas que coordinan el registro, la actualización de stock y la anulación.

Debes estudiar su funcionamiento y adaptar esa misma estructura al proyecto actual.

No debes eliminar esta organización ni sustituirla por una única clase que concentre toda la lógica.

Se deben mantener las siguientes fachadas:

### 5.1. FachadaVenta

Es la fachada principal para registrar una venta.

Su responsabilidad es coordinar todo el proceso de registro de una venta.

Debe:

- Recibir los datos de la venta.
- Validar la información necesaria.
- Coordinar la actualización de stock.
- Coordinar el registro de la venta y sus detalles.
- Gestionar los resultados de cada operación.
- Controlar el estado de la transacción.
- Garantizar que el proceso se ejecute mediante la saga orquestada.

**FachadaVenta debe consumir FachadaActualizacion para actualizar el stock de los productos.**

La lógica original de esta fachada debe reutilizarse y adaptarse a la arquitectura de microservicios.

### 5.2. FachadaActualizacion

Es la fachada encargada de coordinar las operaciones de actualización de stock en MicroServicioProducto.

Debe contemplar las operaciones necesarias para:

- Verificar la disponibilidad de productos.
- Descontar las cantidades correspondientes a una venta.
- Restaurar las cantidades cuando sea necesario ejecutar una compensación.
- Gestionar los resultados de las operaciones.
- Evitar actualizaciones duplicadas mediante idempotencia.

Esta fachada debe utilizar la comunicación mediante RabbitMQ y participar en el mecanismo de Sagas.

No debe acceder directamente a la base de datos de MicroServicioProducto desde MicroServicioVenta.

### 5.3. FachadaAnulacion

Es la fachada principal para anular una venta.

La lógica de anulación ya está implementada en FERRETERIA_JOEL_SERVICIOS.

Debes copiarla y adaptarla para que funcione mediante Sagas orquestadas.

Su responsabilidad es:

- Recibir la solicitud de anulación.
- Verificar que la venta pueda anularse.
- Coordinar la anulación de la venta.
- Coordinar la restauración del stock.
- Actualizar el estado de la venta a Cancelado.
- Controlar los resultados de las operaciones.
- Gestionar los errores y las compensaciones necesarias.

**FachadaAnulacion debe consumir FachadaActualizacion para restaurar el stock de los productos.**

La anulación debe ejecutarse mediante una saga independiente del proceso de registro de ventas, pero utilizando los mismos mecanismos de comunicación y control de transacciones.

### 5.4. Relación entre las fachadas

Se debe conservar la siguiente organización:

**Registro de venta:**

FachadaVenta → FachadaActualizacion → MicroServicioProducto.

Además, FachadaVenta coordina la persistencia de la venta y sus detalles en MicroServicioVenta.

**Anulación de venta:**

FachadaAnulacion → FachadaActualizacion → MicroServicioProducto.

Además, FachadaAnulacion coordina la actualización del estado de la venta en MicroServicioVenta.

La comunicación entre las fachadas debe adaptarse a la arquitectura distribuida mediante mensajes, eventos y Sagas.

No significa que las fachadas deban realizar llamadas directas entre microservicios: deben conservar sus responsabilidades y delegar la comunicación distribuida a los componentes correspondientes.

## 6. Adaptación de las compensaciones de stock

La restauración de stock ya está contemplada en la lógica de FachadaActualizacion del proyecto original.

Debes analizar cómo se realiza y adaptarla al mecanismo de compensaciones de las Sagas.

No es necesario crear una lógica completamente diferente si la existente puede reutilizarse.

Debes garantizar:

- Si el stock fue descontado y posteriormente falla el registro de la venta, se debe ejecutar la compensación correspondiente.
- Si se anula una venta completada, se debe restaurar el stock.
- Las restauraciones deben ser idempotentes.
- No se debe restaurar dos veces el mismo descuento.
- Si una compensación falla, debe quedar registrada para permitir su recuperación.
- Se debe conservar la trazabilidad de las operaciones.

Distinguir claramente entre:

1. Compensación por fallo durante el registro de una venta.
2. Restauración de stock por anulación de una venta ya completada.

Ambos procesos pueden reutilizar la lógica de actualización de stock, pero deben conservar su contexto y control de ejecución.

## 7. Adaptación a Sagas orquestadas

Las fachadas originales deben adaptarse a Sagas orquestadas utilizando RabbitMQ.

La orquestación debe conservar la secuencia lógica de las operaciones originales.

Se debe estudiar DemoSagas para reutilizar sus mecanismos de:

- Orquestación.
- Publicación de eventos.
- Consumo de mensajes.
- Outbox.
- Idempotencia.
- Correlación de mensajes.
- Compensaciones.
- Recuperación de operaciones interrumpidas.

No se debe limitar la implementación a publicar mensajes en RabbitMQ. Debe existir un control real del estado de la saga y de cada operación participante.

Nota : La idea no es eliminar las Fachadas, ya que deben existir estas en la Frontend, de forma lineral en una carpeta llamada Fachadas, si no que el proceso es confuso, y para mejor entendimiento usaremos las fachadas que usan las sagas para todo el proceso

## 8. Base de datos y scripts de MicroServicioVenta

MicroServicioVenta utilizará MySQL como motor de base de datos.

Debes analizar la carpeta Scripts del proyecto FERRETERIA_JOEL_SERVICIOS y extraer de ella la estructura original de las tablas:

- venta
- detalle_venta

Debes adaptar esos scripts al nuevo MicroServicioVenta, conservando los campos, relaciones, restricciones y tipos de datos que correspondan al diseño original.

No debes inventar una estructura diferente si la existente ya cumple con las necesidades del proceso.

Debes incorporar el paquete NuGet correspondiente al proveedor de MySQL, verificando su compatibilidad con la versión de Entity Framework Core utilizada en el proyecto.

Configurar correctamente la conexión a MySQL mediante appsettings y el mecanismo de inyección de dependencias.

**Separación de tablas:**

Las tablas Venta y DetalleVenta serán las únicas tablas de negocio del MicroServicioVenta.

Se permite incorporar tablas técnicas independientes necesarias para implementar correctamente los patrones Outbox, Idempotencia y persistencia del estado de las Sagas.

Estas tablas técnicas no deben confundirse con las tablas de negocio.

El microServicioVentas usara Clean Architecture que de igual forma en el proyecto original ProyectoServicios igual ya usa esa arquitectura, extrae lo necesario

### Estados de Venta

La tabla Venta debe incorporar el campo `outbox_estado` solicitado originalmente, respetando su finalidad dentro del diseño establecido.

Para evitar confusiones, los estados comerciales de la venta serán:

- Pendiente.
- Completado.
- Cancelado.

Este campo representa el estado del proceso de venta y no debe utilizarse como sustituto de la tabla Outbox.

## 9. Implementación del patrón Outbox

Implementar el patrón Transactional Outbox tomando como referencia el proyecto DemoSagas.

Crear una tabla independiente denominada Outbox para almacenar los eventos que deben publicarse en RabbitMQ.

La tabla debe contener, como mínimo:

- Id.
- TipoEvento.
- ContenidoEvento.
- Estado.
- FechaCreacion.
- FechaPublicacion.
- NumeroIntentos.
- CorrelationId.

Los estados de los registros Outbox serán:

- Pendiente: el evento fue almacenado, pero todavía no se publicó.
- Publicado: el evento fue enviado correctamente a RabbitMQ.
- Error: se produjo un error y no fue posible completar su publicación.

La inserción o modificación de la venta y el almacenamiento del evento Outbox deben realizarse dentro de una misma transacción local de MySQL.

Implementar un proceso que consulte los eventos pendientes, los publique en RabbitMQ y actualice su estado.

Si la publicación falla, el evento debe permanecer disponible para reintentos controlados.

Evitar publicar repetidamente eventos que ya fueron procesados correctamente.

## 10. Implementación de RabbitMQ y Sagas orquestadas

Utilizar RabbitMQ como Message Broker para toda la comunicación asíncrona entre los microservicios participantes.

Tomar como referencia obligatoria la implementación existente en DemoSagas.

### 10.1. Exchange y canal de comunicación

Crear un exchange denominado:

`ventascanal`

Este exchange será utilizado para enrutar los mensajes relacionados con el proceso de ventas.

Configurar las credenciales, host, puerto y demás parámetros de RabbitMQ mediante appsettings, evitando escribir credenciales directamente en el código fuente.

El canal AMQP debe administrarse mediante la conexión y los canales proporcionados por RabbitMQ.Client.

### 10.2. Colas

Crear las siguientes colas:

- `ventaCola`: mensajes destinados a MicroServicioVenta.
- `productoCola`: mensajes destinados a MicroServicioProducto.
- `clienteCola`: mensajes destinados a MicroServicioCliente, cuando se requiera comunicación mediante mensajes.
- `usuarioCola`: mensajes destinados a MicroServicioUsuarios, cuando corresponda.

Las colas deben declararse mediante QueueDeclare y configurarse de acuerdo con las necesidades de durabilidad y recuperación de mensajes.

### 10.3. Bindings y Routing Keys

Crear los bindings necesarios para relacionar el exchange `ventascanal` con las colas correspondientes.

Definir routing keys específicas para los eventos y comandos de cada proceso.

Por ejemplo:

- `venta.registrar`
- `venta.completada`
- `venta.cancelar`
- `venta.cancelada`
- `producto.descontar`
- `producto.restaurar`
- `producto.actualizado`

Los nombres definitivos deben mantener una convención uniforme y corresponder a los eventos realmente utilizados por las Sagas.

No basta con declarar las colas: deben existir bindings funcionales que permitan enrutar correctamente los mensajes.

### 10.4. Nuevos componentes RabbitMQ

Analizar los componentes equivalentes existentes en DemoSagas y adaptar su implementación.

Crear los siguientes componentes en los microservicios participantes:

**RabbitPublicador**

Responsable de:

- Establecer la comunicación con RabbitMQ.
- Utilizar las credenciales configuradas en appsettings.
- Publicar mensajes en el exchange `ventascanal`.
- Especificar la routing key correspondiente.
- Publicar los eventos recuperados desde Outbox.
- Gestionar confirmaciones de publicación y errores.

**RabbitConsumidor**

Responsable de:

- Declarar o verificar las colas correspondientes.
- Escuchar los mensajes de las colas asignadas al microservicio.
- Deserializar los mensajes.
- Identificar el tipo de evento recibido.
- Ejecutar el procesamiento correspondiente.
- Gestionar ACK y NACK.
- Evitar procesamientos duplicados.
- Publicar los eventos de respuesta cuando corresponda.

Adaptar los nombres, interfaces y estructuras de estos componentes a las convenciones existentes en DemoSagas.

No crear implementaciones independientes si ya existen componentes reutilizables en ese proyecto.

### 10.5. Estructura de las Sagas

Implementar Sagas orquestadas para los procesos:

- Registro de venta.
- Anulación de venta.

Cada saga debe controlar su propio estado, los pasos ejecutados, las respuestas recibidas y las operaciones compensatorias.

Utilizar CorrelationId para relacionar todos los mensajes pertenecientes a una misma transacción.

Persistir el estado de las Sagas para permitir su recuperación después de una interrupción del servicio.

Utilizar mensajes de solicitud y respuesta para coordinar las operaciones de MicroServicioVenta y MicroServicioProducto.

Implementar mecanismos de reintentos, ACK/NACK, recuperación y manejo de mensajes fallidos.

Estudiar DemoSagas para adaptar la estructura real de sus orquestadores, publicadores, consumidores y eventos.

## 11. Idempotencia

Implementar idempotencia en todos los consumidores que procesen comandos o eventos capaces de modificar información.

Cada operación debe tener un identificador único que permita reconocer si ya fue procesada.

Si RabbitMQ entrega nuevamente un mensaje, el consumidor debe detectar que la operación ya se ejecutó y evitar repetir sus efectos.

Prestar especial atención a:

- Registro de ventas.
- Descuento de stock.
- Restauración de stock.
- Anulación de ventas.
- Publicación y consumo de eventos.

La comprobación de idempotencia y la ejecución de la modificación de datos deben coordinarse de forma transaccional para evitar condiciones de carrera.

Reutilizar la implementación de DemoSagas siempre que sea posible.

## 12. Patrones de diseño obligatorios

### 12.1. Frontend: Facade y Adapter

La frontend debe utilizar obligatoriamente los patrones Facade y Adapter.

Crear una carpeta denominada `Fachadas` para centralizar las fachadas que coordinan las operaciones de la interfaz.

Mantener los Adapter existentes para adaptar las solicitudes y respuestas de los diferentes microservicios.

Las fachadas de la frontend deben ofrecer operaciones sencillas a las páginas Razor y delegar la comunicación con los servicios en los Adapter.

Mantener las fachadas funcionales:

- FachadaVenta.
- FachadaActualizacion.
- FachadaAnulacion.

Adaptar su responsabilidad a la arquitectura distribuida y a las Sagas.

La orquestación y persistencia del estado de las Sagas deben permanecer en los componentes responsables del backend, no duplicarse en la interfaz.

### 12.2. Factory Method

MicroServicioVenta debe implementar Factory Method para la creación de las instancias de los componentes que requieran distintas implementaciones o configuraciones.

No realizar instanciaciones directas dispersas por los casos de uso.

Las fábricas deben centralizar la creación de los objetos correspondientes y facilitar su extensión.

En el proyecto Original ProyectoServicios ya esta implementado el Factory Method

### 12.3. Singleton

Implementar Singleton para el componente responsable de administrar el acceso compartido a la configuración o proveedor de conexión de la base de datos MySQL.

Evitar crear conexiones innecesarias.

El proyecto original en el program.cs ya llama con singleton lo de la base de datos

### 12.4. Result

Utilizar el patrón Result para representar los resultados de las operaciones.

Los casos de uso deben devolver resultados explícitos que permitan identificar:

- Operación exitosa.
- Errores de validación.
- Errores de negocio.
- Errores de persistencia.
- Errores de comunicación.
- Errores relacionados con las Sagas.

Evitar utilizar excepciones como mecanismo habitual para controlar errores esperados.

## 13. Patrón Strategy para algoritmos de descuentos

Implementar obligatoriamente el patrón Strategy en el proceso de ventas.

Este patrón todavía no se encuentra implementado y debe desarrollarse como parte de esta adaptación.

Crear una abstracción común para los algoritmos de descuentos y permitir incorporar nuevas estrategias sin modificar la lógica principal del registro de ventas.

Se deben implementar obligatoriamente dos estrategias:

**Estrategia 1: Descuento por cantidad de productos y precio mínimo**

Aplicar un descuento cuando se cumplan las condiciones establecidas:

- La cantidad de productos debe alcanzar un mínimo configurado.
- El precio o importe de la venta debe alcanzar un mínimo configurado.
- Cuando se cumplan ambas condiciones, calcular el descuento correspondiente.

Los valores mínimos y el porcentaje o importe del descuento deben ser configurables, evitando valores dispersos en el código.

**Estrategia 2: Descuento por cantidad de productos de determinadas marcas**

Aplicar un descuento cuando la venta contenga una cantidad mínima de productos pertenecientes a determinadas marcas.

La estrategia debe:

- Identificar las marcas que participan en la promoción.
- Contabilizar las cantidades de productos de dichas marcas.
- Verificar la cantidad mínima requerida.
- Calcular el descuento correspondiente.

Las marcas y condiciones de la promoción deben ser configurables.

### Integración de Strategy con el proceso de venta

La lógica de descuentos debe ejecutarse antes de confirmar y registrar la venta.

La interfaz debe mostrar los descuentos aplicados y el total resultante.

El backend debe validar y calcular nuevamente los descuentos para evitar que se confíe únicamente en los valores enviados desde el frontend.

Los datos de la venta deben conservar el detalle del descuento aplicado para permitir su consulta posterior y la generación correcta de comprobantes.

Ambas estrategias deben poder utilizarse mediante una abstracción común, sin que FachadaVenta necesite conocer los detalles internos de cada algoritmo.

Implementar Factory Method si resulta necesario para seleccionar o crear las estrategias disponibles.

## 14. MicroServicioReportes: alcance independiente

La generación de reportes NO debe implementarse dentro de MicroServicioVenta.

Se debe desarrollar un MicroServicioReportes independiente.

Este microservicio será responsable del Reporte:

**Reporte: Comprobante de venta**

- Generación automática cuando la venta se complete correctamente.
- Datos generales de la venta.
- Datos del cliente y empleado.
- Detalle de productos y cantidades.
- Precios unitarios e importes.
- Descuentos y total.
- Fecha y hora de generación.
- Personalización con la línea gráfica y logotipo del proyecto.

Esta generacion del reporte igual ya esta implementado en el proyecto PRoyectoServicios, igual saca la logica de ahi esta en el ServicioReportes.

Todos estos procesos ya esta la UI implementada en este proyecto, lo que hay que adaptar es la logica