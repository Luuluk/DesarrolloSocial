using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Datos;

internal sealed record FilaReporte(int Id, string Apellido, string Nombre, string Dni,
    string Localidad, long Cantidad, decimal Monto);

internal sealed record FilaSolicitud(
    int Id,
    DateTime Fecha,
    string Apellido,
    string Nombre,
    string Dni,
    string Localidad,
    string TipoAyuda,
    int TipoAyudaId,
    string Descripcion,
    string Estado,
    Beneficiario Beneficiario);

internal static class ConsultasRepositorio
{
    internal static async Task<List<FilaReporte>> LeerReportesAsync(DateTime inicio, DateTime finExclusivo, int tipoId, bool porSolicitud)
    {
        using var conexion = BeneficiarioRepositorio.CrearConexion();
        await conexion.OpenAsync();

        string origen = porSolicitud ? "" : "INNER JOIN entregas_ayuda e ON e.solicitud_id = s.id";
        string fecha = porSolicitud ? "s.fecha" : "e.fecha";
        string monto = porSolicitud ? "CAST(0 AS DECIMAL(12,2))" : "COALESCE(SUM(e.monto), 0)";
        using var comando = new MySqlCommand($@"
            SELECT b.id, b.apellido, b.nombre, b.dni, COALESCE(l.nombre, 'Sin asignar'),
                   COUNT(*) AS cantidad, {monto} AS monto
            FROM solicitudes s
            JOIN beneficiarios b ON b.id = s.beneficiario_id
            LEFT JOIN localidades l ON l.id = b.localidad_id
            {origen}
            WHERE {fecha} >= @inicio AND {fecha} < @fin
              AND (@tipo = 0 OR s.tipo_ayuda_id = @tipo)
            GROUP BY b.id, b.apellido, b.nombre, b.dni, l.nombre
            ORDER BY {(porSolicitud ? "cantidad DESC, " : "")}b.apellido, b.nombre, b.id", conexion);
        comando.Parameters.AddWithValue("@inicio", inicio);
        comando.Parameters.AddWithValue("@fin", finExclusivo);
        comando.Parameters.AddWithValue("@tipo", tipoId);

        var filas = new List<FilaReporte>();
        using var lector = await comando.ExecuteReaderAsync();
        while (await lector.ReadAsync())
        {
            filas.Add(new FilaReporte(lector.GetInt32(0), lector.GetString(1), lector.GetString(2),
                lector.GetString(3), lector.GetString(4), lector.GetInt64(5), lector.GetDecimal(6)));
        }
        return filas;
    }

    internal static async Task<List<FilaReporte>> LeerEstadosAsync(DateTime inicio, DateTime finExclusivo, int tipoId)
    {
        using var conexion = BeneficiarioRepositorio.CrearConexion();
        await conexion.OpenAsync();
        using var comando = new MySqlCommand(@"
            SELECT COUNT(CASE WHEN estado = 'Pendiente' THEN 1 END),
                   COUNT(CASE WHEN estado = 'Aprobada' THEN 1 END),
                   COUNT(CASE WHEN estado = 'Rechazada' THEN 1 END)
            FROM solicitudes
            WHERE fecha >= @inicio AND fecha < @fin
              AND (@tipo = 0 OR tipo_ayuda_id = @tipo)", conexion);
        comando.Parameters.AddWithValue("@inicio", inicio);
        comando.Parameters.AddWithValue("@fin", finExclusivo);
        comando.Parameters.AddWithValue("@tipo", tipoId);

        using var lector = await comando.ExecuteReaderAsync();
        if (!await lector.ReadAsync()) return new List<FilaReporte>();
        return new List<FilaReporte>
        {
            new(0, "", "", "", "Pendientes", lector.GetInt64(0), 0),
            new(0, "", "", "", "Aprobadas", lector.GetInt64(1), 0),
            new(0, "", "", "", "Rechazadas", lector.GetInt64(2), 0)
        };
    }

    internal static async Task<List<FilaSolicitud>> LeerSolicitudesAsync(
        string? estado, int localidadId, int tipoId,
        DateTime? desde, DateTime? hastaExclusiva)
    {
        using var conexion = BeneficiarioRepositorio.CrearConexion();
        await conexion.OpenAsync();

        const string sql = @"
            SELECT s.id, s.fecha, b.id, b.apellido, b.nombre, b.dni,
                   b.localidad_id, COALESCE(l.nombre, 'Sin asignar'),
                   t.nombre, s.descripcion, s.estado, b.domicilio, b.telefono, b.correo_electronico, s.tipo_ayuda_id, b.foto
            FROM solicitudes AS s
            INNER JOIN beneficiarios AS b ON b.id = s.beneficiario_id
            INNER JOIN tipos_ayuda AS t ON t.id = s.tipo_ayuda_id
            LEFT JOIN localidades AS l ON l.id = b.localidad_id
            WHERE (@estado IS NULL OR s.estado = @estado)
              AND (@localidadId = 0
                   OR b.localidad_id = @localidadId
                   OR (@localidadId = -1 AND b.localidad_id IS NULL))
              AND (@tipoId = 0 OR s.tipo_ayuda_id = @tipoId)
              AND (@desde IS NULL OR s.fecha >= @desde)
              AND (@hastaExclusiva IS NULL OR s.fecha < @hastaExclusiva)
            ORDER BY s.fecha DESC, s.id DESC";

        using var comando = new MySqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@estado", (object?)estado ?? DBNull.Value);
        comando.Parameters.AddWithValue("@localidadId", localidadId);
        comando.Parameters.AddWithValue("@tipoId", tipoId);
        comando.Parameters.AddWithValue("@desde", (object?)desde ?? DBNull.Value);
        comando.Parameters.AddWithValue(
            "@hastaExclusiva", (object?)hastaExclusiva ?? DBNull.Value);

        var filas = new List<FilaSolicitud>();
        using var lector = await comando.ExecuteReaderAsync();

        while (await lector.ReadAsync())
        {
            var beneficiario = new Beneficiario
            {
                Id = lector.GetInt32(2),
                Apellido = lector.GetString(3),
                Nombre = lector.GetString(4),
                Dni = lector.GetString(5),
                LocalidadId = lector.IsDBNull(6) ? null : lector.GetInt32(6),
                Localidad = lector.GetString(7),
                Domicilio = lector.IsDBNull(11) ? string.Empty : lector.GetString(11),
                Telefono = lector.IsDBNull(12) ? string.Empty : lector.GetString(12),
                CorreoElectronico = lector.IsDBNull(13) ? string.Empty : lector.GetString(13),
                Foto = lector.IsDBNull(15) ? null : lector.GetFieldValue<byte[]>(15)
            };

            filas.Add(new FilaSolicitud(
                lector.GetInt32(0),
                lector.GetDateTime(1),
                beneficiario.Apellido,
                beneficiario.Nombre,
                beneficiario.Dni,
                beneficiario.Localidad,
                lector.GetString(8),
                lector.GetInt32(14),
                lector.GetString(9),
                lector.GetString(10),
                beneficiario));
        }

        return filas;
    }

    internal static async Task<(
        long Pendientes, long Aprobadas, long Rechazadas, long Total)> LeerResumenAsync(
            DateTime inicio, DateTime finExclusivo)
    {
        using var conexion = BeneficiarioRepositorio.CrearConexion();
        await conexion.OpenAsync();

        const string sql = @"
            SELECT COUNT(CASE WHEN estado = 'Pendiente' THEN 1 END),
                   COUNT(CASE WHEN estado = 'Aprobada' THEN 1 END),
                   COUNT(CASE WHEN estado = 'Rechazada' THEN 1 END),
                   COUNT(*)
            FROM solicitudes
            WHERE fecha >= @inicio
              AND fecha < @finExclusivo";

        using var comando = new MySqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@inicio", inicio);
        comando.Parameters.AddWithValue("@finExclusivo", finExclusivo);

        using var lector = await comando.ExecuteReaderAsync();

        if (!await lector.ReadAsync())
        {
            throw new InvalidOperationException("La consulta no devolvió el resumen.");
        }

        return (
            lector.GetInt64(0),
            lector.GetInt64(1),
            lector.GetInt64(2),
            lector.GetInt64(3));
    }
}
