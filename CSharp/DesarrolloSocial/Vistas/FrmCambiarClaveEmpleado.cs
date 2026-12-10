using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas;

internal sealed class FrmCambiarClaveEmpleado : Form
{
    internal FrmCambiarClaveEmpleado(SesionUsuario administrador)
    {
        Text = "Cambiar clave de empleado";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(510, 276);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var usuario = new TextBox { Left = 170, Top = 18, Width = 180, MaxLength = 50, AccessibleName = "Usuario del empleado" };
        var confirmar = new Button { Left = 359, Top = 15, Width = 134, Text = "Confirmar usuario" };
        var clave = new TextBox { Left = 170, Top = 81, Width = 322, MaxLength = 128, UseSystemPasswordChar = true, AccessibleName = "Nueva contraseña" };
        var repetir = new TextBox { Left = 170, Top = 117, Width = 322, MaxLength = 128, UseSystemPasswordChar = true, AccessibleName = "Repetir contraseña" };
        var mensaje = new Label { Left = 16, Top = 155, Width = 476, Height = 60, Text = "Confirmá el usuario antes de ingresar la nueva contraseña." };
        var guardar = new Button { Left = 288, Top = 228, Width = 95, Text = "Guardar" };
        var cancelar = new Button { Left = 391, Top = 228, Width = 102, Text = "Cancelar", DialogResult = DialogResult.Cancel };
        Controls.AddRange([
            new Label { Left = 16, Top = 21, AutoSize = true, Text = "Usuario del empleado" },
            new Label { Left = 16, Top = 84, AutoSize = true, Text = "Nueva contraseña" },
            new Label { Left = 16, Top = 120, AutoSize = true, Text = "Repetí la contraseña" },
            usuario, confirmar, clave, repetir, mensaje, guardar, cancelar
        ]);
        NavegacionTeclado.Ordenar(usuario, confirmar, clave, repetir, guardar, cancelar);
        CancelButton = cancelar;
        ActiveControl = usuario;
        SesionUsuario? empleado = null;
        bool ocupado = false;
        FormClosing += (_, e) => e.Cancel = ocupado;
        ActualizarControles();

        confirmar.Click += async (_, _) =>
        {
            if (empleado is not null)
            {
                empleado = null;
                clave.Clear();
                repetir.Clear();
                mensaje.Text = "Confirmá el usuario antes de ingresar la nueva contraseña.";
                ActualizarControles();
                usuario.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(usuario.Text))
            {
                mensaje.Text = "Ingresá el usuario del empleado.";
                usuario.Focus();
                return;
            }

            ocupado = true;
            ActualizarControles();
            try
            {
                empleado = await UsuariosRepositorio.BuscarEmpleadoAsync(administrador, usuario.Text.Trim());
                mensaje.Text = empleado is null
                    ? "No se encontró una cuenta activa de Empleado con ese usuario."
                    : $"Usuario confirmado: {empleado.Nombre}. Escribí la nueva contraseña.";
            }
            catch (MySqlException)
            {
                mensaje.Text = "No se pudo confirmar el usuario. Revisá la conexión a MariaDB.";
            }
            finally
            {
                ocupado = false;
                ActualizarControles();
                if (empleado is not null) clave.Focus();
            }
        };

        guardar.Click += async (_, _) =>
        {
            if (empleado is null) return;
            if (clave.Text.Length < 8 || clave.Text != repetir.Text)
            {
                mensaje.Text = "Escribí dos veces la misma contraseña, de al menos 8 caracteres.";
                clave.Focus();
                return;
            }

            ocupado = true;
            ActualizarControles();
            try
            {
                if (!await UsuariosRepositorio.CambiarClaveEmpleadoAsync(administrador, empleado, clave.Text))
                {
                    mensaje.Text = "No se pudo cambiar la contraseña. Confirmá que ambas cuentas sigan activas.";
                    return;
                }
                AvisoVisual.Mostrar(this, Text, "Se guardó la nueva contraseña.");
                ocupado = false;
                DialogResult = DialogResult.OK;
            }
            catch (MySqlException)
            {
                mensaje.Text = "No se pudo guardar la contraseña. Revisá la conexión a MariaDB.";
            }
            finally
            {
                ocupado = false;
                if (!IsDisposed) ActualizarControles();
            }
        };

        void ActualizarControles()
        {
            usuario.ReadOnly = ocupado || empleado is not null;
            confirmar.Enabled = cancelar.Enabled = !ocupado;
            confirmar.Text = empleado is null ? "Confirmar usuario" : "Cambiar usuario";
            clave.Enabled = repetir.Enabled = guardar.Enabled = !ocupado && empleado is not null;
            AcceptButton = empleado is null ? confirmar : guardar;
        }
    }
}
