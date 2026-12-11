-- Carga ficticia para una base sin beneficiarios ni solicitudes.
-- La marca y los datos se guardan en la misma transacción.
USE desarrollo_social;

CREATE TABLE IF NOT EXISTS cargas_demo (
  nombre varchar(80) NOT NULL PRIMARY KEY
) ENGINE=InnoDB;

START TRANSACTION;

INSERT IGNORE INTO cargas_demo (nombre)
SELECT 'beneficiarios_y_solicitudes_v1'
WHERE NOT EXISTS (SELECT 1 FROM beneficiarios)
  AND NOT EXISTS (SELECT 1 FROM solicitudes);

SET @cargar_guamini = ROW_COUNT();

INSERT INTO beneficiarios (dni, nombre, apellido, localidad_id, domicilio, telefono, correo_electronico)
SELECT demo.dni, demo.nombre, demo.apellido, localidades.id,
       CONCAT('Domicilio ficticio ', demo.numero),
       LPAD(demo.numero, 10, '0'),
       CONCAT('beneficiario', demo.numero, '@guamini.example')
FROM (
    SELECT '99000001' AS dni, 'Abril' AS nombre, 'Acosta' AS apellido, 'Guaminí' AS localidad, 1 AS numero
    UNION ALL SELECT '99000002' AS dni, 'Agustín' AS nombre, 'Benítez' AS apellido, 'Casbas' AS localidad, 2 AS numero
    UNION ALL SELECT '99000003' AS dni, 'Alma' AS nombre, 'Cabrera' AS apellido, 'Bonifacio' AS localidad, 3 AS numero
    UNION ALL SELECT '99000004' AS dni, 'Amparo' AS nombre, 'Díaz' AS apellido, 'Garré' AS localidad, 4 AS numero
    UNION ALL SELECT '99000005' AS dni, 'Ana' AS nombre, 'Escobar' AS apellido, 'Guaminí' AS localidad, 5 AS numero
    UNION ALL SELECT '99000006' AS dni, 'Ariel' AS nombre, 'Ferreyra' AS apellido, 'Casbas' AS localidad, 6 AS numero
    UNION ALL SELECT '99000007' AS dni, 'Belén' AS nombre, 'Giménez' AS apellido, 'Bonifacio' AS localidad, 7 AS numero
    UNION ALL SELECT '99000008' AS dni, 'Bruno' AS nombre, 'Herrera' AS apellido, 'Garré' AS localidad, 8 AS numero
    UNION ALL SELECT '99000009' AS dni, 'Camila' AS nombre, 'Ibarra' AS apellido, 'Guaminí' AS localidad, 9 AS numero
    UNION ALL SELECT '99000010' AS dni, 'Carla' AS nombre, 'Juárez' AS apellido, 'Casbas' AS localidad, 10 AS numero
    UNION ALL SELECT '99000011' AS dni, 'Cecilia' AS nombre, 'Ledesma' AS apellido, 'Bonifacio' AS localidad, 11 AS numero
    UNION ALL SELECT '99000012' AS dni, 'Clara' AS nombre, 'Méndez' AS apellido, 'Garré' AS localidad, 12 AS numero
    UNION ALL SELECT '99000013' AS dni, 'Daniel' AS nombre, 'Navarro' AS apellido, 'Guaminí' AS localidad, 13 AS numero
    UNION ALL SELECT '99000014' AS dni, 'Darío' AS nombre, 'Ortega' AS apellido, 'Casbas' AS localidad, 14 AS numero
    UNION ALL SELECT '99000015' AS dni, 'Elena' AS nombre, 'Pereyra' AS apellido, 'Bonifacio' AS localidad, 15 AS numero
    UNION ALL SELECT '99000016' AS dni, 'Emilia' AS nombre, 'Quiroga' AS apellido, 'Garré' AS localidad, 16 AS numero
    UNION ALL SELECT '99000017' AS dni, 'Ernesto' AS nombre, 'Ramos' AS apellido, 'Guaminí' AS localidad, 17 AS numero
    UNION ALL SELECT '99000018' AS dni, 'Estela' AS nombre, 'Sosa' AS apellido, 'Casbas' AS localidad, 18 AS numero
    UNION ALL SELECT '99000019' AS dni, 'Facundo' AS nombre, 'Torres' AS apellido, 'Bonifacio' AS localidad, 19 AS numero
    UNION ALL SELECT '99000020' AS dni, 'Federico' AS nombre, 'Vega' AS apellido, 'Garré' AS localidad, 20 AS numero
    UNION ALL SELECT '99000021' AS dni, 'Florencia' AS nombre, 'Acosta' AS apellido, 'Guaminí' AS localidad, 21 AS numero
    UNION ALL SELECT '99000022' AS dni, 'Francisco' AS nombre, 'Benítez' AS apellido, 'Casbas' AS localidad, 22 AS numero
    UNION ALL SELECT '99000023' AS dni, 'Gabriela' AS nombre, 'Cabrera' AS apellido, 'Bonifacio' AS localidad, 23 AS numero
    UNION ALL SELECT '99000024' AS dni, 'Hernán' AS nombre, 'Díaz' AS apellido, 'Garré' AS localidad, 24 AS numero
    UNION ALL SELECT '99000025' AS dni, 'Inés' AS nombre, 'Escobar' AS apellido, 'Guaminí' AS localidad, 25 AS numero
    UNION ALL SELECT '99000026' AS dni, 'Iván' AS nombre, 'Ferreyra' AS apellido, 'Casbas' AS localidad, 26 AS numero
    UNION ALL SELECT '99000027' AS dni, 'Jazmín' AS nombre, 'Giménez' AS apellido, 'Bonifacio' AS localidad, 27 AS numero
    UNION ALL SELECT '99000028' AS dni, 'Joaquín' AS nombre, 'Herrera' AS apellido, 'Garré' AS localidad, 28 AS numero
    UNION ALL SELECT '99000029' AS dni, 'Julia' AS nombre, 'Ibarra' AS apellido, 'Guaminí' AS localidad, 29 AS numero
    UNION ALL SELECT '99000030' AS dni, 'Laura' AS nombre, 'Juárez' AS apellido, 'Casbas' AS localidad, 30 AS numero
    UNION ALL SELECT '99000031' AS dni, 'Leandro' AS nombre, 'Ledesma' AS apellido, 'Bonifacio' AS localidad, 31 AS numero
    UNION ALL SELECT '99000032' AS dni, 'Lola' AS nombre, 'Méndez' AS apellido, 'Garré' AS localidad, 32 AS numero
    UNION ALL SELECT '99000033' AS dni, 'Lucía' AS nombre, 'Navarro' AS apellido, 'Guaminí' AS localidad, 33 AS numero
    UNION ALL SELECT '99000034' AS dni, 'Luis' AS nombre, 'Ortega' AS apellido, 'Casbas' AS localidad, 34 AS numero
    UNION ALL SELECT '99000035' AS dni, 'Malena' AS nombre, 'Pereyra' AS apellido, 'Bonifacio' AS localidad, 35 AS numero
    UNION ALL SELECT '99000036' AS dni, 'Manuel' AS nombre, 'Quiroga' AS apellido, 'Garré' AS localidad, 36 AS numero
    UNION ALL SELECT '99000037' AS dni, 'Marcos' AS nombre, 'Ramos' AS apellido, 'Guaminí' AS localidad, 37 AS numero
    UNION ALL SELECT '99000038' AS dni, 'Marina' AS nombre, 'Sosa' AS apellido, 'Casbas' AS localidad, 38 AS numero
    UNION ALL SELECT '99000039' AS dni, 'Martín' AS nombre, 'Torres' AS apellido, 'Bonifacio' AS localidad, 39 AS numero
    UNION ALL SELECT '99000040' AS dni, 'Micaela' AS nombre, 'Vega' AS apellido, 'Garré' AS localidad, 40 AS numero
    UNION ALL SELECT '99000041' AS dni, 'Natalia' AS nombre, 'Acosta' AS apellido, 'Guaminí' AS localidad, 41 AS numero
    UNION ALL SELECT '99000042' AS dni, 'Nicolás' AS nombre, 'Benítez' AS apellido, 'Casbas' AS localidad, 42 AS numero
    UNION ALL SELECT '99000043' AS dni, 'Pablo' AS nombre, 'Cabrera' AS apellido, 'Bonifacio' AS localidad, 43 AS numero
    UNION ALL SELECT '99000044' AS dni, 'Paula' AS nombre, 'Díaz' AS apellido, 'Garré' AS localidad, 44 AS numero
    UNION ALL SELECT '99000045' AS dni, 'Rocío' AS nombre, 'Escobar' AS apellido, 'Guaminí' AS localidad, 45 AS numero
    UNION ALL SELECT '99000046' AS dni, 'Santiago' AS nombre, 'Ferreyra' AS apellido, 'Casbas' AS localidad, 46 AS numero
    UNION ALL SELECT '99000047' AS dni, 'Sofía' AS nombre, 'Giménez' AS apellido, 'Bonifacio' AS localidad, 47 AS numero
    UNION ALL SELECT '99000048' AS dni, 'Tomás' AS nombre, 'Herrera' AS apellido, 'Garré' AS localidad, 48 AS numero
    UNION ALL SELECT '99000049' AS dni, 'Valentina' AS nombre, 'Ibarra' AS apellido, 'Guaminí' AS localidad, 49 AS numero
    UNION ALL SELECT '99000050' AS dni, 'Verónica' AS nombre, 'Juárez' AS apellido, 'Casbas' AS localidad, 50 AS numero
) AS demo
JOIN localidades ON localidades.nombre = demo.localidad
WHERE @cargar_guamini = 1;

INSERT INTO solicitudes
    (beneficiario_id, tipo_ayuda_id, fecha, descripcion, estado,
     motivo_rechazo, monto_solicitado, motivo_aprobacion)
SELECT b.id, t.id,
       DATE_SUB(CURRENT_DATE(), INTERVAL MOD(datos.numero * 2 + serie.numero, 28) DAY)
           + INTERVAL 10 HOUR,
       CONCAT('Solicitud ficticia de ayuda ', LOWER(t.nombre), ' (', serie.numero, ').'),
       CASE MOD(datos.numero + serie.numero, 5)
           WHEN 0 THEN 'Rechazada' WHEN 1 THEN 'Aprobada' WHEN 2 THEN 'Aprobada'
           ELSE 'Pendiente'
       END,
       IF(MOD(datos.numero + serie.numero, 5) = 0, 'Caso ficticio sin documentación completa.', NULL),
       IF(t.nombre = 'Económica', 15000 + datos.numero * 500, NULL),
       IF(MOD(datos.numero + serie.numero, 5) IN (1, 2), 'Caso ficticio aprobado para la demostración.', NULL)
FROM beneficiarios AS b
CROSS JOIN (SELECT 1 AS numero UNION ALL SELECT 2) AS serie
JOIN (
    SELECT id, CAST(dni AS UNSIGNED) - 99000000 AS numero
    FROM beneficiarios WHERE dni BETWEEN '99000001' AND '99000050'
) AS datos ON datos.id = b.id
JOIN tipos_ayuda AS t ON t.nombre = ELT(
    MOD(datos.numero + serie.numero, 5) + 1,
    'Alimentaria', 'Materiales', 'Medicamentos', 'Económica', 'Subsidio'
)
WHERE @cargar_guamini = 1;

-- Completa los contactos faltantes de fichas creadas por la carga de demostración.
UPDATE beneficiarios
SET telefono = CASE WHEN COALESCE(TRIM(telefono), '') = ''
                    THEN LPAD(CAST(dni AS UNSIGNED) - 99000000, 10, '0')
                    ELSE telefono END,
    correo_electronico = CASE WHEN COALESCE(TRIM(correo_electronico), '') = ''
                              THEN CONCAT('beneficiario', CAST(dni AS UNSIGNED) - 99000000, '@guamini.example')
                              ELSE correo_electronico END
WHERE dni REGEXP '^990000[0-9]{2}$'
  AND dni BETWEEN '99000001' AND '99000050'
  AND (
      domicilio = CONCAT('Domicilio ficticio ', CAST(dni AS UNSIGNED) - 99000000)
      OR EXISTS (SELECT 1 FROM cargas_demo WHERE nombre = 'beneficiarios_y_solicitudes_v1')
  )
  AND (COALESCE(TRIM(telefono), '') = '' OR COALESCE(TRIM(correo_electronico), '') = '');

COMMIT;
