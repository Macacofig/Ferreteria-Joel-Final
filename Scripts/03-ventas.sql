-- ============================================================
-- FERRETERÍA JOEL — BASE DE DATOS DEL MICROSERVICIO DE VENTAS
-- Base de datos: bdventas  (base separada por microservicio)
--
-- Incluye: venta, detalle_venta + tablas técnicas
--   outbox, idempotencia, saga_state
-- NO crea FK hacia cliente/empleado porque viven en otras BD.
-- Auditoría NUMÉRICA: UsuarioCreacion/UsuarioModificacion/UsuarioBaja
-- guardan el IdEmpleado de la sesión actual (INT), no el nombre de usuario.
-- La cabecera venta usa auditoría estándar; IdEmpleadoResponsable se
-- conserva únicamente en detalle_venta (autor de cada línea).
-- ============================================================

CREATE DATABASE IF NOT EXISTS bdventas
    DEFAULT CHARACTER SET utf8mb4
    DEFAULT COLLATE utf8mb4_unicode_ci;

USE bdventas;

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

DROP TABLE IF EXISTS saga_state;
DROP TABLE IF EXISTS idempotencia;
DROP TABLE IF EXISTS outbox;
DROP TABLE IF EXISTS detalle_venta;
DROP TABLE IF EXISTS venta;

SET FOREIGN_KEY_CHECKS = 1;

-- ============================================================
-- TABLA DE NEGOCIO: venta
-- ============================================================
CREATE TABLE venta (
    IdVenta INT AUTO_INCREMENT PRIMARY KEY COMMENT 'PK surrogate',

    CodigoVenta VARCHAR(20) NULL UNIQUE COMMENT 'VEN-000001 (se asigna tras insertar)',

    EstadoVenta ENUM('Pendiente','Registrada','Anulada') NOT NULL DEFAULT 'Registrada'
        COMMENT 'Estado comercial visible para el usuario',

    IdCliente INT NOT NULL COMMENT 'FK lógica a MicroServicioClientes',
    NombreCliente VARCHAR(200) NOT NULL COMMENT 'Instantánea del nombre completo',
    CiCliente VARCHAR(30) NULL COMMENT 'Instantánea del CI con extensión',

    MetodoPago ENUM('Efectivo','Tarjeta','Transferencia','QR') NOT NULL DEFAULT 'Efectivo',
    EstadoPago ENUM('Pagado','Pendiente','Anulado') NOT NULL DEFAULT 'Pagado',

    MontoSubtotal DECIMAL(12,2) NOT NULL DEFAULT 0 COMMENT 'Antes de descuentos',
    MontoDescuento DECIMAL(12,2) NOT NULL DEFAULT 0 COMMENT 'Total descuento aplicado',
    DescuentoDetalle VARCHAR(500) NULL COMMENT 'Descripción legible de la estrategia',
    MontoTotal DECIMAL(12,2) NOT NULL DEFAULT 0 COMMENT 'Subtotal - Descuento',

    FechaRegistro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FechaActualizacion DATETIME NULL COMMENT 'Última modificación del registro',
    FechaAnulacion DATETIME NULL COMMENT 'Cuándo se anuló (si aplica)',

    MotivoAnulacion VARCHAR(255) NULL COMMENT 'Por qué se anuló',
    IdEmpleadoAnulacion INT NULL COMMENT 'Quién anuló',
    NombreEmpleadoAnulacion VARCHAR(100) NULL COMMENT 'Nombre de quién anuló',

    NombreEmpleadoResponsable VARCHAR(100) NOT NULL COMMENT 'Nombre de quién registró',

    -- Auditoría estándar: id del empleado de la sesión (bdusuarios.empleado).
    UsuarioCreacion INT NULL COMMENT 'Quién registró la venta',
    UsuarioModificacion INT NULL COMMENT 'Quién modificó la venta',
    UsuarioBaja INT NULL COMMENT 'Quién anuló la venta',
    FechaBaja DATETIME NULL COMMENT 'Cuándo se dio de baja (anulación)',

    -- Campo técnico solicitado en la rúbrica: estado del proceso distribuido
    outbox_estado ENUM('Pendiente','Completado','Cancelado') NOT NULL DEFAULT 'Pendiente'
        COMMENT 'Avance de la saga: Pendiente/Completado/Cancelado',

    INDEX IX_Venta_FechaRegistro (FechaRegistro DESC),
    INDEX IX_Venta_Estado (EstadoVenta),
    INDEX IX_Venta_OutboxEstado (outbox_estado),
    INDEX IX_Venta_Cliente (IdCliente)
) ENGINE=InnoDB COMMENT='Cabecera de ventas';

-- ============================================================
-- TABLA DE NEGOCIO: detalle_venta
-- ============================================================
CREATE TABLE detalle_venta (
    IdDetalleVenta INT AUTO_INCREMENT PRIMARY KEY COMMENT 'PK surrogate',

    IdVenta INT NOT NULL COMMENT 'FK a venta.IdVenta',
    IdProducto INT NOT NULL COMMENT 'FK lógica a MicroServicioProductos',

    NombreProducto VARCHAR(200) NOT NULL COMMENT 'Instantánea del nombre',
    CodigoProducto VARCHAR(50) NOT NULL COMMENT 'Instantánea del código',
    UnidadMedida VARCHAR(30) NOT NULL COMMENT 'Instantánea de la unidad',

    Cantidad INT NOT NULL COMMENT 'Cantidad vendida',
    PrecioUnitario DECIMAL(12,2) NOT NULL COMMENT 'Precio al momento de la venta',
    TotalProducto DECIMAL(12,2) NOT NULL COMMENT 'PrecioUnitario * Cantidad',

    FechaRegistro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IdEmpleadoResponsable INT NOT NULL COMMENT 'Quién registró la línea',

    INDEX IX_DetalleVenta_Venta (IdVenta),
    INDEX IX_DetalleVenta_Producto (IdProducto)
) ENGINE=InnoDB COMMENT='Líneas de venta con instantánea de producto';

-- ============================================================
-- TABLA TÉCNICA: Outbox (eventos pendientes de publicación)
-- ============================================================
CREATE TABLE outbox (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,

    TipoEvento VARCHAR(100) NOT NULL COMMENT 'venta.completada, venta.cancelada, etc.',
    RoutingKey VARCHAR(100) NOT NULL COMMENT 'Clave de enrutamiento RabbitMQ',
    ContenidoEvento JSON NOT NULL COMMENT 'Payload serializado',

    Estado ENUM('Pendiente','Publicado','Error') NOT NULL DEFAULT 'Pendiente',
    FechaCreacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FechaPublicacion DATETIME NULL COMMENT 'Cuándo se confirmó en el broker',

    NumeroIntentos INT NOT NULL DEFAULT 0 COMMENT 'Reintentos de publicación',
    CorrelationId VARCHAR(64) NOT NULL COMMENT 'Correlación de la saga',
    UltimoError TEXT NULL COMMENT 'Último error de publicación',

    INDEX IX_Outbox_Estado (Estado),
    INDEX IX_Outbox_CorrelationId (CorrelationId)
) ENGINE=InnoDB COMMENT='Eventos transaccionales para publicación confiable';

-- ============================================================
-- TABLA TÉCNICA: Idempotencia (consumidores de comandos)
-- ============================================================
CREATE TABLE idempotencia (
    Clave VARCHAR(128) PRIMARY KEY COMMENT 'Clave enviada por el cliente o venta:{idVenta}:descontar|restaurar',
    TipoEvento VARCHAR(100) NOT NULL COMMENT 'venta.registrar, venta.anular, producto.descontar, producto.restaurar',
    Estado VARCHAR(20) NOT NULL DEFAULT 'EnProceso'
        COMMENT 'EnProceso|Completado|Pendiente|Fallido',
    Respuesta JSON NULL COMMENT 'Resultado serializado de la operación',
    FechaRegistro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FechaActualizacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB COMMENT='Claves procesadas para evitar duplicados';

-- ============================================================
-- TABLA TÉCNICA: Estado de las sagas orquestadas
-- ============================================================
CREATE TABLE saga_state (
    IdSaga BIGINT AUTO_INCREMENT PRIMARY KEY,

    CorrelationId VARCHAR(64) NOT NULL UNIQUE COMMENT 'Identificador global de la saga',
    Tipo ENUM('RegistroVenta','AnulacionVenta') NOT NULL COMMENT 'Tipo de saga',
    Estado ENUM('Pendiente','Completado','Cancelado','Compensando','Error')
        NOT NULL DEFAULT 'Pendiente' COMMENT 'Estado actual del orquestador',

    PasoActual VARCHAR(50) NOT NULL COMMENT 'DescontarStock, RestaurarStock, etc.',
    IdVenta INT NOT NULL COMMENT 'Venta asociada',
    Payload JSON NULL COMMENT 'Datos necesarios para reenviar (líneas, motivo, etc.)',

    Intentos INT NOT NULL DEFAULT 0 COMMENT 'Número de reintentos del paso actual',
    UltimoError TEXT NULL COMMENT 'Último error si falló',

    FechaCreacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FechaActualizacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP,

    INDEX IX_Saga_Estado (Estado),
    INDEX IX_Saga_VentaTipo (IdVenta, Tipo),
    INDEX IX_Saga_FechaActualizacion (FechaActualizacion)
) ENGINE=InnoDB COMMENT='Estado persistido de las sagas para recuperación';

-- ============================================================
-- DATOS DE PRUEBA (opcional)
-- ============================================================
-- INSERT INTO venta (...) VALUES ...;

-- ============================================================
-- MIGRACIÓN DE INSTALACIONES EXISTENTES
-- La cabecera venta pasa de IdEmpleadoResponsable a auditoría estándar.
-- IdEmpleadoResponsable se conserva únicamente en detalle_venta.
-- Es idempotente: en una base nueva no hace cambios.
-- ============================================================
SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'venta'
            AND COLUMN_NAME = 'UsuarioCreacion') = 0,
        'ALTER TABLE venta ADD COLUMN UsuarioCreacion INT NULL AFTER NombreEmpleadoResponsable',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'venta'
            AND COLUMN_NAME = 'UsuarioModificacion') = 0,
        'ALTER TABLE venta ADD COLUMN UsuarioModificacion INT NULL AFTER UsuarioCreacion',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'venta'
            AND COLUMN_NAME = 'UsuarioBaja') = 0,
        'ALTER TABLE venta ADD COLUMN UsuarioBaja INT NULL AFTER UsuarioModificacion',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'venta'
            AND COLUMN_NAME = 'FechaBaja') = 0,
        'ALTER TABLE venta ADD COLUMN FechaBaja DATETIME NULL AFTER UsuarioBaja',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- Backfill: el id histórico de IdEmpleadoResponsable pasa a UsuarioCreacion.
SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'venta'
            AND COLUMN_NAME = 'IdEmpleadoResponsable') > 0,
        'UPDATE venta SET UsuarioCreacion = COALESCE(UsuarioCreacion, IdEmpleadoResponsable)',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'venta'
            AND COLUMN_NAME = 'IdEmpleadoResponsable') > 0,
        'ALTER TABLE venta DROP COLUMN IdEmpleadoResponsable',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- ============================================================
-- MIGRACIÓN DE IDEMPOTENCIA: estado y respuesta de la operación
-- ============================================================
SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'idempotencia'
            AND COLUMN_NAME = 'Estado') = 0,
        'ALTER TABLE idempotencia ADD COLUMN Estado VARCHAR(20) NOT NULL DEFAULT ''EnProceso'' AFTER TipoEvento',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'idempotencia'
            AND COLUMN_NAME = 'Respuesta') = 0,
        'ALTER TABLE idempotencia ADD COLUMN Respuesta JSON NULL AFTER Estado',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @sql = (
    SELECT IF(
        (SELECT COUNT(*) FROM information_schema.COLUMNS
          WHERE TABLE_SCHEMA = 'bdventas'
            AND TABLE_NAME = 'idempotencia'
            AND COLUMN_NAME = 'FechaActualizacion') = 0,
        'ALTER TABLE idempotencia ADD COLUMN FechaActualizacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP AFTER FechaRegistro',
        'SELECT 1'
    )
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;