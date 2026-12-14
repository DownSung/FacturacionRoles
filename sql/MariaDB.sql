-- Ejecutar una sola vez en MariaDB o MySQL, desde el cliente SQL o phpMyAdmin.
-- Es una base de práctica. Si ya existe, se detiene sin reemplazar tablas.
CREATE DATABASE facturacion_roles CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE facturacion_roles;
SET NAMES utf8mb4;
SET default_storage_engine=InnoDB;

CREATE TABLE roles (
    id_rol INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE usuarios (
    id_usuario INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    usuario VARCHAR(50) NOT NULL UNIQUE,
    clave_hash VARCHAR(100) NOT NULL,
    estado VARCHAR(10) NOT NULL DEFAULT 'Activo' CHECK (estado IN ('Activo','Inactivo')),
    id_rol INT NOT NULL,
    FOREIGN KEY (id_rol) REFERENCES roles(id_rol)
);

CREATE TABLE categorias (
    id_categoria INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(80) NOT NULL UNIQUE,
    descripcion VARCHAR(200)
);

CREATE TABLE clientes (
    id_cliente INT AUTO_INCREMENT PRIMARY KEY,
    cedula VARCHAR(13) NOT NULL UNIQUE,
    nombre VARCHAR(100) NOT NULL,
    telefono VARCHAR(15),
    direccion VARCHAR(150),
    correo VARCHAR(100)
);

CREATE TABLE productos (
    id_producto INT AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(30) NOT NULL UNIQUE,
    nombre VARCHAR(100) NOT NULL,
    descripcion VARCHAR(200),
    precio DECIMAL(10,2) NOT NULL CHECK (precio >= 0),
    stock INT NOT NULL CHECK (stock >= 0),
    id_categoria INT NOT NULL,
    FOREIGN KEY (id_categoria) REFERENCES categorias(id_categoria)
);

-- Solo se necesita esta parte de facturación para proteger las referencias al eliminar.
CREATE TABLE facturas (
    id_factura INT AUTO_INCREMENT PRIMARY KEY,
    numero_factura VARCHAR(30) NOT NULL UNIQUE,
    fecha DATETIME DEFAULT CURRENT_TIMESTAMP,
    subtotal DECIMAL(10,2) NOT NULL DEFAULT 0,
    iva DECIMAL(10,2) NOT NULL DEFAULT 0,
    total DECIMAL(10,2) NOT NULL DEFAULT 0,
    id_cliente INT NOT NULL,
    id_usuario INT NOT NULL,
    FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente) ON DELETE RESTRICT,
    FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario)
);

CREATE TABLE detalle_factura (
    id_detalle INT AUTO_INCREMENT PRIMARY KEY,
    id_factura INT NOT NULL,
    id_producto INT NOT NULL,
    cantidad INT NOT NULL CHECK (cantidad > 0),
    precio_unitario DECIMAL(10,2) NOT NULL CHECK (precio_unitario >= 0),
    subtotal DECIMAL(10,2) NOT NULL CHECK (subtotal >= 0),
    FOREIGN KEY (id_factura) REFERENCES facturas(id_factura),
    FOREIGN KEY (id_producto) REFERENCES productos(id_producto) ON DELETE RESTRICT
);

START TRANSACTION;
INSERT INTO roles (id_rol,nombre) VALUES
    (1,'Admin'), (2,'Operador'), (3,'Consulta');

-- Cuentas ficticias para la demostración. Las claves de acceso están en el README.
INSERT INTO usuarios (id_usuario,nombre,usuario,clave_hash,estado,id_rol) VALUES
    (1,'Daniela Ruiz','admin','$2b$12$XTYyCnW3Op2JmE/hg5wD9ePgLXATTH8noDDfUzxgMsriuKKvkR8de','Activo',1),
    (2,'Mateo López','operador','$2b$12$TzVCwJBqz8CcP0eiw/UhEu9Eib106lp4oFy2SfYpJICVbhEQRv.q.','Activo',2),
    (3,'Lucía Vega','consulta','$2b$12$s1fjPWLEKmfy/AlO0Q64L.A1evlPrXgMNpBUlnRMVlo0vqPqMHUS6','Activo',3);

INSERT INTO categorias (id_categoria,nombre,descripcion) VALUES
    (1,'Electrodomésticos','Equipos para el hogar'),
    (2,'Accesorios','Accesorios de oficina y tecnología'),
    (3,'Limpieza','Artículos de limpieza'),
    (4,'Alimentos','Alimentos y bebidas'),
    (5,'Papelería','Útiles escolares y de oficina');

INSERT INTO clientes (id_cliente,cedula,nombre,telefono,direccion,correo) VALUES
    (1,'1800000001','Almacén Central','0990000001','Atocha','central@example.com'),
    (2,'1800000002','Bazar La Estación','0990000002','La Vicentina','bazar@example.com'),
    (3,'1800000003','Café Bolívar','0990000003','Av. Cevallos','cafe@example.com'),
    (4,'1800000004','Librería Andina','0990000004','Ficoa','libreria@example.com'),
    (5,'1800000005','Mercado del Valle','0990000005','Izamba','valle@example.com'),
    (6,'1800000006','Papelería El Sol','0990000006','Huachi Chico','sol@example.com');

INSERT INTO productos (id_producto,codigo,nombre,descripcion,precio,stock,id_categoria) VALUES
    (1,'ALI-001','Aceite vegetal 1 L','Botella de un litro',2.50,50,4),
    (2,'TEC-002','Cable USB tipo C','Longitud de un metro',4.30,28,2),
    (3,'ELE-003','Cafetera de filtro','Capacidad de seis tazas',38.99,7,1),
    (4,'PAP-004','Cuaderno A4','100 hojas a cuadros',2.75,130,5),
    (5,'LIM-005','Detergente 1 kg','Uso doméstico',3.80,30,3),
    (6,'PAP-006','Resma de papel A4','500 hojas',4.50,15,5);

-- Los dos primeros registros con id 1 prueban la integridad referencial.
INSERT INTO facturas (id_factura,numero_factura,id_cliente,id_usuario,subtotal,iva,total)
    VALUES (1,'DEMO-001',1,1,5.00,0.00,5.00);
INSERT INTO detalle_factura (id_detalle,id_factura,id_producto,cantidad,precio_unitario,subtotal)
    VALUES (1,1,1,2,2.50,5.00);
COMMIT;
