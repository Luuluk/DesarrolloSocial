using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySqlConnector;

namespace DesarrolloSocial.Vistas
{
    internal class FrmResumenSolicitudes : Form
    {
        private readonly DateTimePicker desde = new()
        {
            Format = DateTimePickerFormat.Short,
            Width = 125
        };

        private readonly DateTimePicker hasta = new()
        {
            Format = DateTimePickerFormat.Short,
            Width = 125
        };

        private readonly Button btnConsultar = new()
        {
            Text = "Consultar",
            AutoSize = true
        };

        private readonly Label resultado = new()
        {
            AutoSize = true,
            Padding = new Padding(0, 12, 0, 0)
        };

        public FrmResumenSolicitudes()
        {
            Text = "Resumen de solicitudes por estado";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(480, 250);

            DateTime hoy = DateTime.Today;
            desde.Value = new DateTime(hoy.Year, hoy.Month, 1);
            hasta.Value = hoy;

            var filtros = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false
            };

            filtros.Controls.AddRange(new Control[]
            {
                new Label { Text = "Desde", AutoSize = true, Margin = new Padding(3, 7, 3, 0) },
                desde,
                new Label { Text = "Hasta", AutoSize = true, Margin = new Padding(10, 7, 3, 0) },
                hasta,
                btnConsultar
            });

            var contenido = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(14)
            };

            contenido.Controls.Add(filtros);
            contenido.Controls.Add(resultado);
            Controls.Add(contenido);

            Shown += async (sender, e) => await CargarAsync();
            btnConsultar.Click += async (sender, e) => await CargarAsync();
        }

        private async Task CargarAsync()
        {
            DateTime inicio = desde.Value.Date;
            DateTime fin = hasta.Value.Date;

            if (inicio > fin)
            {
                resultado.Text = "La fecha Desde debe ser anterior o igual a Hasta.";
                return;
            }

            btnConsultar.Enabled = false;
            desde.Enabled = false;
            hasta.Enabled = false;
            resultado.Text = "Consultando…";

            try
            {
                var resumen = await ConsultarAsync(inicio, fin.AddDays(1));

                if (!IsDisposed)
                {
                    resultado.Text =
                        $"Período: {inicio:dd/MM/yyyy} al {fin:dd/MM/yyyy}\n\n" +
                        $"Pendientes: {resumen.Pendientes}\n" +
                        $"Aprobadas: {resumen.Aprobadas}\n" +
                        $"Rechazadas: {resumen.Rechazadas}\n\n" +
                        $"Total de solicitudes: {resumen.Total}";
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    resultado.Text = "No se pudo cargar el resumen.";
                    MessageBox.Show(this, ex.Message, "Error al consultar");
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    btnConsultar.Enabled = true;
                    desde.Enabled = true;
                    hasta.Enabled = true;
                }
            }
        }

        private static async Task<(
            long Pendientes, long Aprobadas, long Rechazadas, long Total)> ConsultarAsync(
                DateTime inicio, DateTime finExclusivo)
        {
            using var conexion = DesarrolloSocial.Datos.BeneficiarioRepositorio.CrearConexion();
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
}