# Scripts — Ferretería Joel

Orden de ejecución de los scripts de base de datos del sistema final.

| Archivo | Motor / base | Contenido |
| --- | --- | --- |
| `01-usuarios.sql` | MySQL · `bdusuarios` | Empleado + bitácora, apellidos (`PrimerApellido` / `SegundoApellido` opcional) y auditoría numérica. Integra la antigua migración `04-usuarios-apellidos-migracion.sql`. |
| `02-productos.sql` | MySQL · `bdproductos` | Categoría, marca, producto e histórico con auditoría numérica. |
| `03-clientes.sql` | PostgreSQL · `bdclientes` | Cliente con `ci INTEGER` + `extension` y contactos, ambos con auditoría numérica. |
| `05-proveedores-auditoria-mongo.js` | MongoDB · `bdproveedores` | Backfill de estado/fechas y conversión de auditoría de texto a id numérico. |

Los scripts `01`, `02` y `03` son los que Docker monta en
`/docker-entrypoint-initdb.d/` (ver `docker-compose.yml`), por lo que se
ejecutan solos la primera vez que se crea el volumen de cada base.

## Auditoría numérica

`usuario_creacion`, `usuario_modificacion` y `usuario_baja` guardan el
`IdEmpleado` del usuario de la sesión actual (INT), nunca el nombre de
usuario. Los datos semilla usan los ids de `bdusuarios.empleado`:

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

Los scripts `01` y `03` incluyen bloques idempotentes que convierten una
instalación anterior:

- apellidos: rellena `PrimerApellido` / `SegundoApellido` desde `Apellido`;
- clientes: convierte `ci` de texto a entero y crea `extension`;
- auditoría: convierte columnas de texto a `INTEGER` / `INT`.

La antigua migración `04-usuarios-apellidos-migracion.sql` quedó fusionada
dentro de `01-usuarios.sql`; ya no es necesario ejecutarla por separado.

Para bases ya creadas, ejecutar manualmente:

```powershell
docker exec -i ferreteria-mysql-usuarios mysql -uroot -pusuarios_root_2026 < Scripts/01-usuarios.sql
docker exec -i ferreteria-mysql-productos mysql -uroot -pproductos_root_2026 < Scripts/02-productos.sql
docker exec -i ferreteria-postgres-clientes psql -U clientes -d bdclientes < Scripts/03-clientes.sql
docker cp Scripts/05-proveedores-auditoria-mongo.js ferreteria-mongo-proveedores:/tmp/05.js
docker exec ferreteria-mongo-proveedores mongosh --file /tmp/05.js
```

`migrar_proveedores_antiguo_a_mongo.js` importa los proveedores del esquema
relacional anterior y `migrar_usuarios_apellidos.ps1` verifica los usuarios y
credenciales de Keycloak sin eliminar ni cambiar contraseñas.
