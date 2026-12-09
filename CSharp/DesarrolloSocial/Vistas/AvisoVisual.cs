using System.Drawing;
using System.Windows.Forms;

namespace DesarrolloSocial.Vistas
{
    internal static class AvisoVisual
    {
        public static bool Mostrar(Form origen, string titulo, string mensaje, bool confirmar = false)
        {
            using var ventana = new Form
            {
                Text = titulo,
                ClientSize = new Size(480, 158),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };
            var texto = new Label
            {
                Text = mensaje,
                Location = new Point(22, 23),
                Size = new Size(435, 78)
            };
            var aceptar = new Button
            {
                Text = confirmar ? "Confirmar" : "Aceptar",
                DialogResult = DialogResult.OK,
                Location = new Point(22, 110),
                Size = new Size(106, 33)
            };
            ventana.Controls.AddRange(new Control[] { texto, aceptar });
            if (confirmar)
            {
                var cancelar = new Button
                {
                    Text = "Cancelar",
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(140, 110),
                    Size = new Size(106, 33)
                };
                ventana.Controls.Add(cancelar);
                ventana.CancelButton = cancelar;
                ventana.ActiveControl = cancelar;
            }
            else
            {
                ventana.AcceptButton = aceptar;
            }

            return ventana.ShowDialog(origen) == DialogResult.OK;
        }
    }
}
