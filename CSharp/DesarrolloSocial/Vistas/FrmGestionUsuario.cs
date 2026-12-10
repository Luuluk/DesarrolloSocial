using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas;

internal sealed class FrmGestionUsuario : Form
{
    internal FrmGestionUsuario(SesionUsuario administrador, bool alta)
    {
        Text = alta ? "Crear usuario" : "Cambiar clave de empleado";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(470, alta ? 272 : 236);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Font;

        var campos = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 0, TabStop = false
        };
        campos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var usuario = new TextBox { MaxLength = 50, AccessibleName = "Usuario" };
        var rol = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Perfil" };
        rol.Items.AddRange(["Empleado", "Administrador"]);
        rol.SelectedIndex = 0;
        var clave = new TextBox { MaxLength = 128, UseSystemPasswordChar = true, AccessibleName = "Contraseña" };
        var repetir = new TextBox { MaxLength = 128, UseSystemPasswordChar = true, AccessibleName = "Repetir contraseña" };
        AgregarCampo("&Usuario", usuario);
        if (alta)
            AgregarCampo("&Perfil", rol);
        AgregarCampo("Contra&seña", clave);
        AgregarCampo("&Repetí la contraseña", repetir);

        var mensaje = new Label { Dock = DockStyle.Fill, AccessibleName = "Resultado" };
        int filaMensaje = campos.RowCount++;
        campos.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        campos.Controls.Add(mensaje, 0, filaMensaje);
        campos.SetColumnSpan(mensaje, 2);

        var guardar = new Button { Text = alta ? "&Crear usuario" : "&Guardar", AutoSize = true };
        var cancelar = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel };
        var acciones = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, TabStop = false };
        acciones.TabIndex = campos.RowCount * 2;
        acciones.Controls.AddRange([cancelar, guardar]);
        guardar.TabIndex = 0;
        cancelar.TabIndex = 1;
        campos.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        campos.Controls.Add(acciones, 0, campos.RowCount++);
        campos.SetColumnSpan(acciones, 2);

        Controls.Add(campos);
        AcceptButton = guardar;
        CancelButton = cancelar;
        ActiveControl = usuario;
        bool guardando = false;
        FormClosing += (_, e) => e.Cancel = guardando;
        guardar.Click += async (_, _) =>
        {
            string nombre = usuario.Text.Trim();
            string nuevaClave = clave.Text;
            if (nombre.Length == 0)
            {
                mensaje.Text = "Completá el nombre de usuario.";
                usuario.Focus();
                return;
            }
            if (nuevaClave.Length < 8 || nuevaClave != repetir.Text)
            {
                mensaje.Text = "Escribí dos veces la misma contraseña, de al menos 8 caracteres.";
                clave.Focus();
                return;
            }

            guardando = true;
            campos.Enabled = false;
            ControlBox = false;
            try
            {
                var resultado = await UsuariosRepositorio.GuardarAsync(
                    administrador, nombre, nuevaClave, alta ? (string)rol.SelectedItem! : null);
                if (resultado == ResultadoCuenta.Guardada)
                {
                    AvisoVisual.Mostrar(this, Text, alta ? "Se creó la cuenta." : "Se guardó la nueva contraseña.");
                    guardando = false;
                    DialogResult = DialogResult.OK;
                    return;
                }
                mensaje.Text = resultado switch
                {
                    ResultadoCuenta.UsuarioDuplicado => "Ese nombre de usuario ya existe.",
                    ResultadoCuenta.EmpleadoNoDisponible => "No se pudo cambiar la clave. Revisá que ambas cuentas sigan activas y que la cuenta elegida sea de Empleado.",
                    _ => "Hace falta una cuenta activa de Administrador."
                };
            }
            catch (MySqlException)
            {
                mensaje.Text = "No se pudo guardar. Revisá la conexión a MariaDB y los permisos.";
            }
            finally
            {
                guardando = false;
                if (!IsDisposed)
                {
                    campos.Enabled = true;
                    ControlBox = true;
                }
            }
        };

        void AgregarCampo(string texto, Control control)
        {
            int fila = campos.RowCount++;
            campos.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            var etiqueta = new Label { Text = texto, Anchor = AnchorStyles.Left, AutoSize = true };
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            etiqueta.TabIndex = fila * 2;
            control.TabIndex = fila * 2 + 1;
            campos.Controls.Add(etiqueta, 0, fila);
            campos.Controls.Add(control, 1, fila);
        }
    }
}
