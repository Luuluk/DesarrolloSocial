-- Completa fichas de una base de demostración que ya tiene beneficiarios.
-- Conserva los datos cargados y los vínculos con solicitudes y entregas.
USE desarrollo_social;

START TRANSACTION;

UPDATE beneficiarios AS b
CROSS JOIN (
    SELECT MIN(id) AS id FROM localidades WHERE nombre = 'Guaminí'
) AS localidad_demo
SET b.dni = COALESCE(IF(TRIM(b.dni) = '', NULL, b.dni), CAST(98000000 + b.id AS CHAR)),
    b.nombre = COALESCE(IF(TRIM(b.nombre) = '', NULL, b.nombre), 'Alex'),
    b.apellido = COALESCE(IF(TRIM(b.apellido) = '', NULL, b.apellido), 'Ejemplo'),
    b.localidad_id = COALESCE(b.localidad_id, localidad_demo.id),
    b.domicilio = COALESCE(IF(TRIM(b.domicilio) = '', NULL, b.domicilio), CONCAT('Calle de Prueba ', b.id)),
    b.telefono = COALESCE(IF(TRIM(b.telefono) = '', NULL, b.telefono), LPAD(b.id, 10, '0')),
    b.correo_electronico = COALESCE(
        IF(TRIM(b.correo_electronico) = '', NULL, b.correo_electronico), CONCAT('ficha', b.id, '@guamini.example')
    )
WHERE TRIM(b.dni) = '' OR TRIM(b.nombre) = '' OR TRIM(b.apellido) = ''
   OR b.localidad_id IS NULL OR COALESCE(TRIM(b.domicilio), '') = ''
   OR COALESCE(TRIM(b.telefono), '') = '' OR COALESCE(TRIM(b.correo_electronico), '') = '';

SELECT ROW_COUNT() AS fichas_completadas;

COMMIT;

SELECT COUNT(*) AS total_fichas,
       COUNT(CASE WHEN TRIM(dni) = '' OR TRIM(nombre) = '' OR TRIM(apellido) = ''
                    OR localidad_id IS NULL OR COALESCE(TRIM(domicilio), '') = ''
                    OR COALESCE(TRIM(telefono), '') = ''
                    OR COALESCE(TRIM(correo_electronico), '') = '' THEN 1 END) AS fichas_incompletas
FROM beneficiarios;
