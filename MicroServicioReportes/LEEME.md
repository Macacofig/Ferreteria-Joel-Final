# Reportes de inventario y ventas

Las páginas existentes `/Reportes/Ventas` (inventario) y
`/Reportes/Estadisticas` (ventas por producto) consultan la API por Gateway.
Los comprobantes existentes conservan sus rutas y comportamiento.

## Rutas autenticadas

- `GET /api/reportes/ventas?stockMinimo=10&precioMaximo=500`
- `GET /api/reportes/estadisticas?cantidadMinima=3&metodoPago=Efectivo`
- Añadir `/pdf` o `/excel` **antes** de `?` para exportar el mismo informe.

Inventario incluye productos activos con stock **>=** al mínimo y precio
**<=** al máximo. Ventas incluye detalles con cantidad **>** al umbral,
filtrados por Efectivo, Tarjeta o Transferencia; agrupa por código de producto,
excluye ventas pendientes, anuladas y no pagadas. Los descuentos de cabecera
se distribuyen proporcionalmente entre los detalles para calcular importes
netos. La participación se calcula sobre el importe de las filas filtradas.
Sin coincidencias se devuelve un informe vacío con totales cero, no un error.

El servicio consulta APIs, no las bases de otros microservicios:

- `Servicios:ProductosApiUrl` → `api/productos/catalogo?soloActivos=true`.
- `Servicios:VentasApiUrl` → `api/ventas/por-producto`, agregado en una consulta
  SQL parametrizada dentro de Ventas (evita una llamada por venta).

Cada petición reenvía el JWT validado del usuario. Fecha de emisión explícita
en `America/La_Paz`, tanto en pantalla como en PDF/Excel.

## Circuit Breaker, Timeout y Retry

`Infraestructura/Integracion/ResilienciaReportes.cs` configura un pipeline
independiente por dependencia usando `Microsoft.Extensions.Http.Resilience`:

- **Timeout:** 3 segundos por intento; 12 segundos totales por consulta HTTP.
  La lectura del cuerpo queda dentro del intento mediante
  `BufferRespuestaReporteHandler`. HttpClient tiene un límite adicional de 14 s.
- **Retry:** hasta 2 reintentos (3 intentos en total), espera inicial de 200 ms,
  backoff exponencial y jitter. Solo métodos seguros. Trata fallos de conexión,
  timeout, HTTP 408/429/5xx; no repite 400/401/403/404 ni cancelaciones del usuario.
- **Circuit Breaker:** abre con al menos 4 intentos y 50% de fallos dentro
  de 30 s; permanece abierto 15 s y luego permite una prueba de recuperación.
  El estado se comparte entre solicitudes de la misma dependencia.

No se devuelven informes parciales ni datos inventados cuando falla el origen.
Circuito abierto/conexión fallida → 503; timeout → 504; respuesta de origen
inválida → 502. El frontend presenta un mensaje y permite volver a intentar.
Los eventos de resiliencia aparecen en los logs estándar de .NET/Polly.

## Verificación

```powershell
dotnet test Tests/MicroServicioReportes.Tests/MicroServicioReportes.Tests.csproj
docker compose up -d --build microservicio-ventas microservicio-reportes ferreteria-web
```

Las pruebas cubren filtros, límites, totales, porcentajes, exportación sin
datos, celdas numéricas y texto seguro en Excel, reintentos, errores permanentes,
timeout, cancelación y apertura/recuperación del circuito sin detener servicios.
