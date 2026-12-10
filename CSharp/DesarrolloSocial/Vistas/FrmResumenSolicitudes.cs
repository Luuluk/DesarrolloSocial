using DesarrolloSocial.Datos;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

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
                var resumen = await ConsultasRepositorio.LeerResumenAsync(inicio, fin.AddDays(1));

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
    }
}