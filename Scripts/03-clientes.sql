-- ============================================================
-- FERRETERÍA JOEL — BASE DE DATOS DEL MICROSERVICIO DE CLIENTES
-- Motor: PostgreSQL 16   |   Base de datos: bdclientes
--
-- Mismo esquema que crea InicializadorEsquema.cs al arrancar el
-- microservicio (idempotente), más datos semilla. Sirve como
-- evidencia del diseño de la BDD y para cargar datos de ejemplo.
-- Docker lo monta en /docker-entrypoint-initdb.d/03-clientes.sql.
--
-- La cédula de identidad se separa en dos columnas:
--   ci        INTEGER      (solo dígitos)
--   extension VARCHAR(5)   (p. ej. LP, CB, SC)
-- La auditoría es NUMÉRICA: usuario_creacion, usuario_modificacion
-- y usuario_baja guardan el IdEmpleado de la sesión actual, no el
-- nombre de usuario.
-- ============================================================

CREATE TABLE IF NOT EXISTS cliente (
    id_cliente           SERIAL PRIMARY KEY,
    ci                   INTEGER,
    extension            VARCHAR(5),
    nombre               VARCHAR(100) NOT NULL,
    apellido             VARCHAR(100) NOT NULL,
    correo               VARCHAR(100),
    telefono             VARCHAR(20),
    direccion            VARCHAR(150),
    activo               BOOLEAN      NOT NULL DEFAULT TRUE,
    fecha_creacion       TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    usuario_creacion     INTEGER,
    fecha_modificacion   TIMESTAMPTZ,
    usuario_modificacion INTEGER,
    fecha_baja           TIMESTAMPTZ,
    usuario_baja         INTEGER
);

-- Compatibilidad con bases ya creadas.
ALTER TABLE cliente ADD COLUMN IF NOT EXISTS extension VARCHAR(5);
ALTER TABLE cliente ADD COLUMN IF NOT EXISTS fecha_baja TIMESTAMPTZ;
ALTER TABLE cliente ADD COLUMN IF NOT EXISTS usuario_baja INTEGER;

-- Traduce un nombre de usuario histórico (auditoría antigua en texto) al
-- IdEmpleado numérico usado por el sistema. Vive en el esquema temporal,
-- por lo que desaparece al cerrar la sesión de psql.
CREATE OR REPLACE FUNCTION pg_temp.id_empleado_desde_usuario(texto TEXT)
RETURNS INTEGER
LANGUAGE SQL
IMMUTABLE
AS $$
    SELECT CASE LOWER(TRIM(texto))
        WHEN 'jrios'      THEN 1
        WHEN 'mlopez'     THEN 2
        WHEN 'cmendoza'   THEN 3
        WHEN 'agutierrez' THEN 4
        WHEN 'lfernandez' THEN 5
        WHEN 'sramirez'   THEN 6
        WHEN 'dtorres'    THEN 7
        WHEN 'lvargas'    THEN 8
        WHEN 'pcastillo'  THEN 9
        WHEN 'erojas'     THEN 10
        ELSE NULL
    END;
$$;

-- Migración de instalaciones anteriores: CI de texto a número y
-- auditoría de texto a id numérico. Idempotente.
DO $migracion$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente'
           AND column_name = 'ci'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        DROP INDEX IF EXISTS ux_cliente_ci;
        ALTER TABLE cliente ALTER COLUMN ci DROP DEFAULT;
        ALTER TABLE cliente ALTER COLUMN ci TYPE INTEGER
            USING NULLIF(
                regexp_replace(COALESCE(ci::text, ''), '[^0-9]', '', 'g'),
                '')::INTEGER;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente'
           AND column_name = 'usuario_creacion'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        ALTER TABLE cliente ALTER COLUMN usuario_creacion DROP DEFAULT;
        ALTER TABLE cliente ALTER COLUMN usuario_creacion DROP NOT NULL;
        ALTER TABLE cliente ALTER COLUMN usuario_creacion TYPE INTEGER
            USING CASE
                WHEN TRIM(COALESCE(usuario_creacion::text, '')) ~ '^[0-9]+$'
                    THEN TRIM(usuario_creacion::text)::INTEGER
                ELSE pg_temp.id_empleado_desde_usuario(usuario_creacion::text)
            END;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente'
           AND column_name = 'usuario_modificacion'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        ALTER TABLE cliente ALTER COLUMN usuario_modificacion DROP DEFAULT;
        ALTER TABLE cliente ALTER COLUMN usuario_modificacion TYPE INTEGER
            USING CASE
                WHEN TRIM(COALESCE(usuario_modificacion::text, '')) ~ '^[0-9]+$'
                    THEN TRIM(usuario_modificacion::text)::INTEGER
                ELSE pg_temp.id_empleado_desde_usuario(usuario_modificacion::text)
            END;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente'
           AND column_name = 'usuario_baja'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        ALTER TABLE cliente ALTER COLUMN usuario_baja DROP DEFAULT;
        ALTER TABLE cliente ALTER COLUMN usuario_baja TYPE INTEGER
            USING CASE
                WHEN TRIM(COALESCE(usuario_baja::text, '')) ~ '^[0-9]+$'
                    THEN TRIM(usuario_baja::text)::INTEGER
                ELSE pg_temp.id_empleado_desde_usuario(usuario_baja::text)
            END;
    END IF;
END
$migracion$;

-- La CI es obligatoria; su unicidad es por (ci, extensión), de modo que el
-- mismo número puede existir con distintas extensiones. COALESCE hace que una
-- extensión nula también cuente como un único valor.
DROP INDEX IF EXISTS ux_cliente_ci;
CREATE UNIQUE INDEX IF NOT EXISTS ux_cliente_ci_extension
    ON cliente (ci, COALESCE(extension, ''));

-- Segunda tabla del microservicio: personas de contacto por cliente.
-- Incluye auditoría completa (creación, modificación y baja lógica).
CREATE TABLE IF NOT EXISTS cliente_contacto (
    id_contacto          SERIAL PRIMARY KEY,
    id_cliente           INTEGER      NOT NULL
                             REFERENCES cliente (id_cliente) ON DELETE RESTRICT,
    nombre               VARCHAR(100) NOT NULL,
    cargo                VARCHAR(50),
    telefono             VARCHAR(20),
    correo               VARCHAR(100),
    activo               BOOLEAN      NOT NULL DEFAULT TRUE,
    fecha_creacion       TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    usuario_creacion     INTEGER,
    fecha_modificacion   TIMESTAMPTZ,
    usuario_modificacion INTEGER,
    fecha_baja           TIMESTAMPTZ,
    usuario_baja         INTEGER
);

ALTER TABLE cliente_contacto ADD COLUMN IF NOT EXISTS fecha_baja TIMESTAMPTZ;
ALTER TABLE cliente_contacto ADD COLUMN IF NOT EXISTS usuario_baja INTEGER;

DO $migracion_contacto$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente_contacto'
           AND column_name = 'usuario_creacion'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_creacion DROP DEFAULT;
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_creacion DROP NOT NULL;
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_creacion TYPE INTEGER
            USING CASE
                WHEN TRIM(COALESCE(usuario_creacion::text, '')) ~ '^[0-9]+$'
                    THEN TRIM(usuario_creacion::text)::INTEGER
                ELSE pg_temp.id_empleado_desde_usuario(usuario_creacion::text)
            END;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente_contacto'
           AND column_name = 'usuario_modificacion'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_modificacion DROP DEFAULT;
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_modificacion TYPE INTEGER
            USING CASE
                WHEN TRIM(COALESCE(usuario_modificacion::text, '')) ~ '^[0-9]+$'
                    THEN TRIM(usuario_modificacion::text)::INTEGER
                ELSE pg_temp.id_empleado_desde_usuario(usuario_modificacion::text)
            END;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
         WHERE table_name = 'cliente_contacto'
           AND column_name = 'usuario_baja'
           AND data_type NOT IN ('integer', 'bigint', 'smallint')
    ) THEN
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_baja DROP DEFAULT;
        ALTER TABLE cliente_contacto ALTER COLUMN usuario_baja TYPE INTEGER
            USING CASE
                WHEN TRIM(COALESCE(usuario_baja::text, '')) ~ '^[0-9]+$'
                    THEN TRIM(usuario_baja::text)::INTEGER
                ELSE pg_temp.id_empleado_desde_usuario(usuario_baja::text)
            END;
    END IF;
END
$migracion_contacto$;

CREATE INDEX IF NOT EXISTS ix_contacto_cliente_activo
    ON cliente_contacto (id_cliente, activo);

-- ============================================================
-- DATOS SEMILLA — CLIENTES (9)
-- Auditoría numérica: jrios = 1, mlopez = 2, cmendoza = 3,
-- agutierrez = 4 (ids de bdusuarios.empleado).
-- ============================================================
INSERT INTO cliente (ci, extension, nombre, apellido, correo, telefono, direccion, usuario_creacion)
VALUES
    (4567123, 'CB', 'Roberto',  'Salazar',   'roberto.salazar@correo.com',  '71230001', 'Av. Blanco Galindo km 4, Cochabamba', 1),
    (5123456, 'CB', 'Carmen',   'Quispe',    'carmen.quispe@correo.com',    '71230002', 'Calle Jordán 520, Cochabamba',        1),
    (6234567, 'CB', 'Fernando', 'Mamani',    'fernando.mamani@correo.com',  '71230003', 'Av. Petrolera km 3, Cochabamba',      2),
    (7345678, 'CB', 'Patricia', 'Condori',   'patricia.condori@correo.com', '71230004', 'Calle Lanza 310, Cochabamba',         2),
    (8456789, 'CB', 'Gustavo',  'Flores',    'gustavo.flores@correo.com',   '71230005', 'Av. América 1250, Cochabamba',        2),
    (3567890, 'CB', 'Daniela',  'Arce',      'daniela.arce@correo.com',     '71230006', 'Av. Villazón km 2, Cochabamba',       3),
    (9678901, 'CB', 'Marcelo',  'Choque',    'marcelo.choque@correo.com',   '71230007', 'Av. Ayacucho 780, Cochabamba',        3),
    (2789012, 'CB', 'Verónica', 'Rocha',     'veronica.rocha@correo.com',   '71230008', 'Calle Bolívar 145, Quillacollo',      4),
    (1890123, 'CB', 'Álvaro',   'Peredo',    NULL,                          '71230009', 'Av. Circunvalación 600, Cochabamba',  4)
ON CONFLICT DO NOTHING;

-- Auditoría explícita de los datos semilla (RF-08): creación, modificación
-- y baja. Así el script evidencia quién y cuándo realizó cada acción.
UPDATE cliente
   SET fecha_creacion       = '2026-11-20 09:00:00+00'::TIMESTAMPTZ,
       usuario_creacion     = 1,
       fecha_modificacion   = '2026-11-21 11:30:00+00'::TIMESTAMPTZ,
       usuario_modificacion = 2
 WHERE ci IN (4567123, 5123456, 6234567, 7345678, 8456789,
              3567890, 9678901, 2789012, 1890123);

-- Ejemplo de baja lógica con auditoría: la fila se conserva y se registra
-- quién la dio de baja y cuándo (nunca se elimina físicamente).
UPDATE cliente
   SET activo               = FALSE,
       fecha_modificacion   = '2026-11-23 16:45:00+00'::TIMESTAMPTZ,
       usuario_modificacion = 4,
       fecha_baja           = '2026-11-23 16:45:00+00'::TIMESTAMPTZ,
       usuario_baja         = 4
 WHERE ci = 1890123;

-- ============================================================
-- DATOS SEMILLA — CONTACTOS
-- Se ejecuta después de los clientes para que las FK existan.
-- ============================================================
INSERT INTO cliente_contacto (id_cliente, nombre, cargo, telefono, correo, usuario_creacion)
SELECT c.id_cliente, v.nombre, v.cargo, v.telefono, v.correo, 1
FROM cliente c
JOIN (VALUES
    (4567123, 'Ana Salazar',  'Jefa de compras', '71231001', 'ana.salazar@correo.com'),
    (5123456, 'Luis Quispe',  'Encargado',       '71231002', 'luis.quispe@correo.com'),
    (6234567, 'Rosa Mamani',  'Almacenera',      '71231003', 'rosa.mamani@correo.com')
) AS v(ci, nombre, cargo, telefono, correo) ON v.ci = c.ci
ON CONFLICT DO NOTHING;

-- La segunda tabla también deja evidencia de creación y modificación.
UPDATE cliente_contacto
   SET fecha_creacion       = '2026-11-20 10:00:00+00'::TIMESTAMPTZ,
       usuario_creacion     = 1,
       fecha_modificacion   = '2026-11-22 12:00:00+00'::TIMESTAMPTZ,
       usuario_modificacion = 2
 WHERE correo IN ('ana.salazar@correo.com',
                  'luis.quispe@correo.com',
                  'rosa.mamani@correo.com');

-- ============================================================
-- Verificación: CI separada en número + extensión y auditoría numérica.
-- ============================================================
SELECT id_cliente, ci, extension, nombre, apellido, activo,
       usuario_creacion, usuario_modificacion, usuario_baja
FROM cliente
ORDER BY id_cliente;
