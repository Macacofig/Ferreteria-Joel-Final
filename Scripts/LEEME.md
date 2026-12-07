# Scripts — Ferretería Joel

Orden de ejecución de los scripts de base de datos del sistema final.

| Archivo | Motor / base | Contenido |
| --- | --- | --- |
| `01-usuarios.sql` | MySQL · `bdusuarios` | Empleado + bitácora, apellidos (`PrimerApellido` / `SegundoApellido` opcional) y auditoría numérica. Integra la antigua migración `04-usuarios-apellidos-migracion.sql`. |
| `02-productos.sql` | MySQL · `bdproductos` | Categoría, marca, producto e histórico con auditoría numérica. |
| `03-clientes.sql` | PostgreSQL · `bdclientes` | Cliente con `ci INTEGER` + `extension` y contactos, ambos con auditoría numérica. |
| `03-ventas.sql` | MySQL · `bdventas` | Venta con auditoría estándar, detalle, outbox, idempotencia y sagas. |
| `04-reportes.sql` | MySQL · `bdreportes` | Persistencia del microservicio de reportes. |
| `05-proveedores-auditoria-mongo.js` | MongoDB · `bdproveedores` | Backfill de estado/fechas y conversión de auditoría de texto a id numérico. |

Los scripts SQL anteriores son los que Docker monta en
`/docker-entrypoint-initdb.d/` (ver `docker-compose.yml`), por lo que se
ejecutan solos la primera vez que se crea el volumen de cada base.

## Auditoría numérica

`usuario_creacion`, `usuario_modificacion` y `usuario_baja` guardan el
`IdEmpleado` del usuario de la sesión actual (INT), nunca el nombre de
usuario. Los datos semilla usan los ids de `bdusuarios.empleado`:

`IdEmpleadoResponsable` se conserva solo en `historico_producto` y
`detalle_venta`. Las cabeceras usan los campos estándar de auditoría.

Clientes exige CI y permite omitir la extensión. La unicidad corresponde a
`(ci, COALESCE(extension, ''))`, no al número de CI por separado.

Docker configura `America/La_Paz` (UTC-4) en los servicios, `-04:00` en
MySQL y `America/La_Paz` en PostgreSQL. PostgreSQL conserva los instantes
como `timestamptz`; su API puede serializarlos en UTC (`Z`), aunque las
consultas de la base los presentan en hora boliviana.

| Id | Usuario |
| --- | --- |
| 1 | `jrios` |
| 2 | `mlopez` |
| 3 | `cmendoza` |
| 4 | `agutierrez` |
| 5 | `lfernandez` |
| 6 | `sramirez` |
| 7 | `dtorres` |
| 8 | `lvargas` |
| 9 | `pcastillo` |
| 10 | `erojas` |

## Migraciones sobre volúmenes existentes

Los scripts incluyen bloques idempotentes que convierten una
instalación anterior:

- apellidos: rellena `PrimerApellido` / `SegundoApellido` desde `Apellido`;
- clientes: convierte `ci` de texto a entero y crea `extension`;
- auditoría: convierte columnas de texto a `INTEGER` / `INT`.
- auditoría estándar: elimina `IdEmpleadoResponsable` de empleado,
  categoría, marca, producto y cabecera de venta; en venta copia primero
  el responsable histórico a `UsuarioCreacion`.

La antigua migración `04-usuarios-apellidos-migracion.sql` quedó fusionada
dentro de `01-usuarios.sql`; ya no es necesario ejecutarla por separado.

**Advertencia:** los scripts completos de MySQL contienen `DROP TABLE`.
No ejecutarlos sobre bases con datos que se desean conservar. Hacer un
respaldo y ejecutar únicamente los bloques de migración correspondientes,
seleccionando antes la base con `USE`. Los scripts de inicialización no se
repiten al recrear contenedores si el volumen ya existe.

El script MongoDB de auditoría puede ejecutarse por separado:

```powershell
docker cp Scripts/05-proveedores-auditoria-mongo.js ferreteria-mongo-proveedores:/tmp/05.js
docker exec ferreteria-mongo-proveedores mongosh --file /tmp/05.js
```

`migrar_proveedores_antiguo_a_mongo.js` importa los proveedores del esquema
relacional anterior y `migrar_usuarios_apellidos.ps1` verifica los usuarios y
credenciales de Keycloak sin eliminar ni cambiar contraseñas.
