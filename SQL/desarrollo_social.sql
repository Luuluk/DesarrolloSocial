CREATE DATABASE IF NOT EXISTS desarrollo_social CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE desarrollo_social;

-- Esquema inicial y catálogos, sin datos personales ni cuentas de demostración.
CREATE TABLE IF NOT EXISTS `localidades` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre` varchar(80) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_localidades_nombre` (`nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `tipos_ayuda` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre` varchar(100) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_tipos_ayuda_nombre` (`nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `beneficiarios` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `dni` varchar(20) NOT NULL,
  `nombre` varchar(100) NOT NULL,
  `apellido` varchar(100) NOT NULL,
  `localidad_id` int(11) DEFAULT NULL,
  `domicilio` varchar(150) DEFAULT NULL,
  `telefono` varchar(30) DEFAULT NULL,
  `correo_electronico` varchar(254) DEFAULT NULL,
  `foto` mediumblob DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_beneficiarios_dni` (`dni`),
  KEY `fk_beneficiarios_localidad` (`localidad_id`),
  CONSTRAINT `fk_beneficiarios_localidad` FOREIGN KEY (`localidad_id`) REFERENCES `localidades` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `solicitudes` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `beneficiario_id` int(11) NOT NULL,
  `tipo_ayuda_id` int(11) NOT NULL,
  `fecha` datetime NOT NULL DEFAULT current_timestamp(),
  `descripcion` varchar(500) NOT NULL,
  `estado` enum('Pendiente','Aprobada','Rechazada') NOT NULL DEFAULT 'Pendiente',
  `motivo_rechazo` varchar(500) DEFAULT NULL,
  `monto_solicitado` decimal(12,0) DEFAULT NULL,
  `motivo_aprobacion` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `fk_solicitudes_beneficiario` (`beneficiario_id`),
  KEY `fk_solicitudes_tipo_ayuda` (`tipo_ayuda_id`),
  CONSTRAINT `fk_solicitudes_beneficiario` FOREIGN KEY (`beneficiario_id`) REFERENCES `beneficiarios` (`id`),
  CONSTRAINT `fk_solicitudes_tipo_ayuda` FOREIGN KEY (`tipo_ayuda_id`) REFERENCES `tipos_ayuda` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `entregas_ayuda` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `solicitud_id` int(11) NOT NULL,
  `fecha` datetime NOT NULL DEFAULT current_timestamp(),
  `descripcion` varchar(500) NOT NULL,
  `monto` decimal(12,2) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_entregas_solicitud` (`solicitud_id`),
  CONSTRAINT `fk_entregas_solicitud` FOREIGN KEY (`solicitud_id`) REFERENCES `solicitudes` (`id`),
  CONSTRAINT `chk_entregas_monto` CHECK (`monto` is null or `monto` >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `usuarios` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre_usuario` varchar(50) NOT NULL,
  `rol` enum('Empleado','Administrador') NOT NULL,
  `activo` tinyint(1) NOT NULL DEFAULT 1,
  `sal` binary(16) NOT NULL,
  `hash_contrasena` binary(32) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_usuarios_nombre` (`nombre_usuario`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

START TRANSACTION;

INSERT IGNORE INTO localidades (nombre)
VALUES ('Guaminí'), ('Casbas'), ('Bonifacio'), ('Garré');

INSERT IGNORE INTO tipos_ayuda (nombre)
VALUES ('Alimentaria'), ('Materiales'), ('Medicamentos'), ('Económica'), ('Subsidio');

COMMIT;
