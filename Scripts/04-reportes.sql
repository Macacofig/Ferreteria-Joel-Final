CREATE DATABASE IF NOT EXISTS bdreportes;
USE bdreportes;

CREATE TABLE IF NOT EXISTS factura (
    IdFactura INT AUTO_INCREMENT PRIMARY KEY,
    IdVenta INT NOT NULL UNIQUE,
    CodigoVenta VARCHAR(50) NOT NULL,
    FechaGeneracion DATETIME NOT NULL,
    UsuarioGeneracion VARCHAR(100) NOT NULL,
    NombreCliente VARCHAR(200) NOT NULL,
    CiCliente VARCHAR(50) NOT NULL,
    NombreEmpleadoResponsable VARCHAR(100) NOT NULL,
    NombreEmpleadoAnulacion VARCHAR(100) NULL,
    Subtotal DECIMAL(18,2) NOT NULL,
    Descuento DECIMAL(18,2) NOT NULL,
    DescuentoDetalle VARCHAR(255) NULL,
    Total DECIMAL(18,2) NOT NULL,
    MetodoPago VARCHAR(50) NOT NULL,
    EstadoPago VARCHAR(50) NOT NULL
);

CREATE TABLE IF NOT EXISTS factura_detalle (
    IdDetalleFactura INT AUTO_INCREMENT PRIMARY KEY,
    IdFactura INT NOT NULL,
    IdProducto INT NOT NULL,
    NombreProducto VARCHAR(200) NOT NULL,
    CodigoProducto VARCHAR(50) NOT NULL,
    Unidad VARCHAR(20) NOT NULL,
    Cantidad INT NOT NULL,
    PrecioUnitario DECIMAL(18,2) NOT NULL,
    Total DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_FacturaDetalle_Factura FOREIGN KEY (IdFactura) REFERENCES factura(IdFactura) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS idempotencia (
    IdempotenciaKey VARCHAR(100) PRIMARY KEY,
    FechaRegistro DATETIME NOT NULL
);
