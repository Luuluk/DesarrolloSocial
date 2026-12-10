using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Datos
{
    internal record TipoAyuda(int Id, string Nombre);

    internal record SolicitudResumen(
        int Id,
        DateTime Fecha,
        string TipoAyuda,
        string Descripcion,
        string Estado,
        DateTime? FechaEntrega,
        string? DescripcionEntrega,
        decimal? MontoEntrega,
        string? MotivoRechazo, decimal? MontoSolicitado, string? MotivoAprobacion);

    internal class BeneficiarioRepositorio
    {
        internal static MySqlConnection CrearConexion() =>
            new(ConexionMariaDb.Cadena);

        internal async Task CrearBackupAsync(string destino)
        {
            using var conexion = CrearConexion();
            var configuracion = new MySqlConnectionStringBuilder(conexion.ConnectionString);

            await DesarrolloSocial.Controladores.BackupControlador.ExportarAsync(
                destino,
                configuracion.Server,
                configuracion.Port,
                configuracion.UserID,
                configuracion.Password,
                configuracion.Database);
        }

        public async Task<List<Beneficiario>> ListarAsync()
        {
            var beneficiarios = new List<Beneficiario>();

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                SELECT b.id, b.dni, b.nombre, b.apellido,
                       b.localidad_id, COALESCE(l.nombre, 'Sin asignar'),
                       b.domicilio, b.telefono, b.correo_electronico, b.foto
                FROM beneficiarios AS b
                LEFT JOIN localidades AS l ON l.id = b.localidad_id
                ORDER BY b.apellido, b.nombre, b.id";

            using var comando = new MySqlCommand(sql, conexion);
            using var lector = await comando.ExecuteReaderAsync();

            while (await lector.ReadAsync())
            {
                beneficiarios.Add(new Beneficiario
                {
                    Id = lector.GetInt32(0),
                    Dni = lector.GetString(1),
                    Nombre = lector.GetString(2),
                    Apellido = lector.GetString(3),
                    LocalidadId = lector.IsDBNull(4) ? null : lector.GetInt32(4),
                    Localidad = lector.GetString(5),
                    Domicilio = lector.IsDBNull(6) ? string.Empty : lector.GetString(6),
                    Telefono = lector.IsDBNull(7) ? string.Empty : lector.GetString(7),
                    CorreoElectronico = lector.IsDBNull(8) ? string.Empty : lector.GetString(8),
                    Foto = lector.IsDBNull(9) ? null : lector.GetFieldValue<byte[]>(9)
                });
            }

            return beneficiarios;
        }

        public async Task<List<Localidad>> ListarLocalidadesAsync()
        {
            var localidades = new List<Localidad>();

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = "SELECT id, nombre FROM localidades ORDER BY nombre";

            using var comando = new MySqlCommand(sql, conexion);
            using var lector = await comando.ExecuteReaderAsync();

            while (await lector.ReadAsync())
            {
                localidades.Add(new Localidad(lector.GetInt32(0), lector.GetString(1)));
            }

            return localidades;
        }

        public async Task GuardarAsync(Beneficiario beneficiario)
        {
            if (ValidacionBeneficiario.Revisar(beneficiario).FirstOrDefault() is { } error)
                throw new ArgumentException(error.Mensaje, nameof(beneficiario));

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                INSERT INTO beneficiarios
                    (dni, nombre, apellido, localidad_id, domicilio, telefono, correo_electronico, foto)
                VALUES (@dni, @nombre, @apellido, @localidad, @domicilio, @telefono, @correo, @foto)";

            using var comando = new MySqlCommand(sql, conexion);
            AgregarParametrosBeneficiario(comando, beneficiario);

            await comando.ExecuteNonQueryAsync();
            beneficiario.Id = (int)comando.LastInsertedId;
        }

        public async Task ActualizarAsync(Beneficiario beneficiario, bool puedeEditarDni)
        {
            if (ValidacionBeneficiario.Revisar(beneficiario, puedeEditarDni).FirstOrDefault() is { } error)
                throw new ArgumentException(error.Mensaje, nameof(beneficiario));

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            string asignacionDni = puedeEditarDni ? "dni = @dni, " : string.Empty;
            string sql = $@"
                UPDATE beneficiarios
                SET {asignacionDni}nombre = @nombre, apellido = @apellido,
                    localidad_id = @localidad, domicilio = @domicilio,
                    telefono = @telefono, correo_electronico = @correo, foto = @foto
                WHERE id = @id";

            using var comando = new MySqlCommand(sql, conexion);
            AgregarParametrosBeneficiario(comando, beneficiario);
            comando.Parameters.AddWithValue("@id", beneficiario.Id);

            if (await comando.ExecuteNonQueryAsync() == 0)
            {
                throw new InvalidOperationException("El beneficiario ya no está disponible.");
            }
        }

        public async Task<bool> GuardarFotoAsync(int id, byte[] foto)
        {
            using var conexion = CrearConexion();
            await conexion.OpenAsync();
            using var comando = new MySqlCommand(
                "UPDATE beneficiarios SET foto = @foto WHERE id = @id", conexion);
            comando.Parameters.AddWithValue("@foto", foto);
            comando.Parameters.AddWithValue("@id", id);
            return await comando.ExecuteNonQueryAsync() == 1;
        }

        public async Task<bool> EliminarBeneficiarioSinHistorialAsync(int id)
        {
            using var conexion = CrearConexion();
            await conexion.OpenAsync();
            using var comando = new MySqlCommand(@"
                DELETE FROM beneficiarios WHERE id = @id
                  AND NOT EXISTS (SELECT 1 FROM solicitudes WHERE beneficiario_id = @id)", conexion);
            comando.Parameters.AddWithValue("@id", id);
            return await comando.ExecuteNonQueryAsync() == 1;
        }

        private static void AgregarParametrosBeneficiario(
            MySqlCommand comando, Beneficiario beneficiario)
        {
            comando.Parameters.AddWithValue("@dni", beneficiario.Dni);
            comando.Parameters.AddWithValue("@domicilio", NuloSiVacio(beneficiario.Domicilio));
            comando.Parameters.AddWithValue("@telefono", NuloSiVacio(beneficiario.Telefono));
            comando.Parameters.AddWithValue("@correo", NuloSiVacio(beneficiario.CorreoElectronico));
            comando.Parameters.AddWithValue("@foto", (object?)beneficiario.Foto ?? DBNull.Value);
            comando.Parameters.AddWithValue("@nombre", beneficiario.Nombre);
            comando.Parameters.AddWithValue("@apellido", beneficiario.Apellido);
            comando.Parameters.AddWithValue(
                "@localidad", (object?)beneficiario.LocalidadId ?? DBNull.Value);
        }

        private static object NuloSiVacio(string texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? DBNull.Value : texto.Trim();
        }

        public async Task<bool> EditarSolicitudPendienteAsync(
            int id, int tipoAnterior, string descripcionAnterior,
            int tipoNuevo, string descripcionNueva)
        {
            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                UPDATE solicitudes
                SET tipo_ayuda_id = @tipoNuevo, descripcion = @descripcionNueva
                WHERE id = @id AND estado = 'Pendiente'
                    AND tipo_ayuda_id = @tipoAnterior
                    AND BINARY descripcion = BINARY @descripcionAnterior";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@id", id);
            comando.Parameters.AddWithValue("@tipoAnterior", tipoAnterior);
            comando.Parameters.AddWithValue("@descripcionAnterior", descripcionAnterior);
            comando.Parameters.AddWithValue("@tipoNuevo", tipoNuevo);
            comando.Parameters.AddWithValue("@descripcionNueva", descripcionNueva);

            return await comando.ExecuteNonQueryAsync() == 1;
        }

        public async Task<bool> EliminarSolicitudPendienteAsync(int solicitudId, int beneficiarioId)
        {
            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                DELETE FROM solicitudes
                WHERE id = @solicitudId
                  AND beneficiario_id = @beneficiarioId
                  AND estado = 'Pendiente'
                  AND NOT EXISTS (
                      SELECT 1 FROM entregas_ayuda WHERE solicitud_id = @solicitudId
                  )";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@solicitudId", solicitudId);
            comando.Parameters.AddWithValue("@beneficiarioId", beneficiarioId);
            return await comando.ExecuteNonQueryAsync() == 1;
        }

        public async Task<List<TipoAyuda>> ListarTiposAyudaAsync()
        {
            var tipos = new List<TipoAyuda>();

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = "SELECT id, nombre FROM tipos_ayuda ORDER BY nombre";

            using var comando = new MySqlCommand(sql, conexion);
            using var lector = await comando.ExecuteReaderAsync();

            while (await lector.ReadAsync())
            {
                tipos.Add(new TipoAyuda(lector.GetInt32(0), lector.GetString(1)));
            }

            return tipos;
        }

        public async Task<List<SolicitudResumen>> ListarSolicitudesAsync(int beneficiarioId)
        {
            var solicitudes = new List<SolicitudResumen>();

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                SELECT s.id, s.fecha, t.nombre, s.descripcion, s.estado,
                       e.fecha, e.descripcion, e.monto, s.motivo_rechazo, s.monto_solicitado, s.motivo_aprobacion
                FROM solicitudes AS s
                INNER JOIN tipos_ayuda AS t ON t.id = s.tipo_ayuda_id
                LEFT JOIN entregas_ayuda AS e ON e.solicitud_id = s.id
                WHERE s.beneficiario_id = @beneficiarioId
                ORDER BY s.fecha DESC, s.id DESC";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@beneficiarioId", beneficiarioId);

            using var lector = await comando.ExecuteReaderAsync();

            while (await lector.ReadAsync())
            {
                solicitudes.Add(new SolicitudResumen(
                    lector.GetInt32(0),
                    lector.GetDateTime(1),
                    lector.GetString(2),
                    lector.GetString(3),
                    lector.GetString(4),
                    lector.IsDBNull(5) ? null : lector.GetDateTime(5),
                    lector.IsDBNull(6) ? null : lector.GetString(6),
                    lector.IsDBNull(7) ? null : lector.GetDecimal(7),
                    lector.IsDBNull(8) ? null : lector.GetString(8),
                    lector.IsDBNull(9) ? null : lector.GetDecimal(9),
                    lector.IsDBNull(10) ? null : lector.GetString(10)));
            }

            return solicitudes;
        }

        public async Task GuardarSolicitudAsync(
            int beneficiarioId, int tipoAyudaId, string descripcion, decimal? montoSolicitado = null)
        {
            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                INSERT INTO solicitudes (beneficiario_id, tipo_ayuda_id, descripcion, monto_solicitado)
                VALUES (@beneficiarioId, @tipoAyudaId, @descripcion, @montoSolicitado)";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@beneficiarioId", beneficiarioId);
            comando.Parameters.AddWithValue("@tipoAyudaId", tipoAyudaId);
            comando.Parameters.AddWithValue("@montoSolicitado", (object?)montoSolicitado ?? DBNull.Value);
            comando.Parameters.AddWithValue("@descripcion", descripcion);

            await comando.ExecuteNonQueryAsync();
        }

        public async Task<bool> ResolverSolicitudAsync(
            int solicitudId, int beneficiarioId, bool aprobar, string? motivoRechazo = null, string? motivoAprobacion = null)
        {
            string? motivo = aprobar ? null : motivoRechazo?.Trim();

            if (!aprobar && (string.IsNullOrEmpty(motivo) || motivo.Length > 500))
            {
                throw new ArgumentException(
                    "Ingresá un motivo de rechazo de hasta 500 caracteres.",
                    nameof(motivoRechazo));
            }

            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                UPDATE solicitudes
                SET estado = @estado,
                    motivo_rechazo = @motivo, motivo_aprobacion = @motivoAprobacion
                WHERE id = @solicitudId
                  AND beneficiario_id = @beneficiarioId
                  AND estado = 'Pendiente'";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@estado", aprobar ? "Aprobada" : "Rechazada");
            comando.Parameters.AddWithValue("@motivo", (object?)motivo ?? DBNull.Value);
            comando.Parameters.AddWithValue("@motivoAprobacion",
                aprobar ? NuloSiVacio(motivoAprobacion ?? string.Empty) : DBNull.Value);
            comando.Parameters.AddWithValue("@solicitudId", solicitudId);
            comando.Parameters.AddWithValue("@beneficiarioId", beneficiarioId);

            return await comando.ExecuteNonQueryAsync() == 1;
        }

        public async Task<bool> RegistrarEntregaAsync(
            int solicitudId, int beneficiarioId, string descripcion, decimal? monto)
        {
            using var conexion = CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                INSERT INTO entregas_ayuda (solicitud_id, descripcion, monto)
                SELECT id, @descripcion, @monto
                FROM solicitudes
                WHERE id = @solicitudId
                  AND beneficiario_id = @beneficiarioId
                  AND estado = 'Aprobada'";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@solicitudId", solicitudId);
            comando.Parameters.AddWithValue("@beneficiarioId", beneficiarioId);
            comando.Parameters.AddWithValue("@descripcion", descripcion);
            comando.Parameters.AddWithValue("@monto", (object?)monto ?? DBNull.Value);

            try
            {
                return await comando.ExecuteNonQueryAsync() == 1;
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                return false;
            }
        }
    }
}
