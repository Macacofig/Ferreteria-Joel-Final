using Npgsql;
using MicroServicioClientes.Infraestructura.Conexion;

namespace MicroServicioClientes.Infraestructura.Persistencia;

/// <summary>
/// Crea las tablas <c>cliente</c> y <c>cliente_contacto</c> al arrancar
/// (es idempotente) y migra instalaciones anteriores: la CI pasa a ser un
/// número con extensión y la auditoría guarda el id numérico del empleado.
/// </summary>
public sealed class InicializadorEsquema : IHostedService
{
    private const int MaximoIntentos = 6;

    private const string Esquema = """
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

        -- Bases creadas antes de RF-08: la baja lógica también se audita.
        ALTER TABLE cliente ADD COLUMN IF NOT EXISTS fecha_baja TIMESTAMPTZ;
        ALTER TABLE cliente ADD COLUMN IF NOT EXISTS usuario_baja INTEGER;
        ALTER TABLE cliente ADD COLUMN IF NOT EXISTS extension VARCHAR(5);

        -- Traduce nombres de usuario históricos (auditoría en texto) al id
        -- numérico del empleado. La función temporal solo vive en esta sesión.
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

        -- Migración de la CI de texto a número y de la auditoría de texto a id.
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

        -- La CI es obligatoria; la unicidad es por (ci, extensión) para que el
        -- mismo número pueda existir con distintas extensiones. COALESCE hace
        -- que una extensión nula también cuente como un único valor.
        DROP INDEX IF EXISTS ux_cliente_ci;
        CREATE UNIQUE INDEX IF NOT EXISTS ux_cliente_ci_extension
            ON cliente (ci, COALESCE(extension, ''));

        -- Segunda tabla del microservicio: personas de contacto por cliente.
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
        """;

    private readonly IFabricaConexion _fabrica;
    private readonly ILogger<InicializadorEsquema> _logger;

    public InicializadorEsquema(IFabricaConexion fabrica, ILogger<InicializadorEsquema> logger)
    {
        _fabrica = fabrica;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancelacion)
    {
        for (int intento = 1; intento <= MaximoIntentos; intento++)
        {
            try
            {
                await using NpgsqlConnection conexion = _fabrica.Crear();
                await conexion.OpenAsync(cancelacion);

                await using var comando = new NpgsqlCommand(Esquema, conexion);
                await comando.ExecuteNonQueryAsync(cancelacion);

                _logger.LogInformation("Esquema de clientes y contactos verificado.");
                return;
            }
            catch (NpgsqlException ex)
            {
                if (intento == MaximoIntentos)
                {
                    _logger.LogError(ex, "No se pudo preparar el esquema de clientes.");
                    return;
                }

                _logger.LogWarning(
                    "PostgreSQL no está disponible (intento {Intento}/{Maximo}). Se reintenta en 3 s.",
                    intento, MaximoIntentos);

                await Task.Delay(TimeSpan.FromSeconds(3), cancelacion);
            }
        }
    }

    public Task StopAsync(CancellationToken cancelacion) => Task.CompletedTask;
}
