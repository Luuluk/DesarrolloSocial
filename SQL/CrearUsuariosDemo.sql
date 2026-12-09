-- Ejecutar como script en la conexión MariaDB de DBeaver, después de desarrollo_social.sql.
-- Conserva las cuentas existentes, incluidas las contraseñas ya cambiadas.
USE desarrollo_social;

INSERT INTO usuarios (nombre_usuario, rol, sal, hash_contrasena)
VALUES
    ('admin_guamini', 'Administrador', 0x84B4D616D77DB63156176988966F4D5D, 0x91C587067AEC04797276712243EC99FF8A053BBB0F0124B240F0EE248D7B4251),
    ('empleado_guamini', 'Empleado', 0x781FA0AAA14121C850A0D3C8006EE018, 0xA20FB2AC7B4132C1B20C498FB47EDA4198FE6ABF76557C7F8448B8D971C45D12)
ON DUPLICATE KEY UPDATE id = id;
