using System.Security.Cryptography;
using DesarrolloSocial.Datos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas;

internal sealed class FrmCambiarClaveEmpleado : Form
{
    internal FrmCambiarClaveEmpleado()
    {
        Text = "Cambiar clave de empleado";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(450, 222);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var usuario = new TextBox { Left = 164, Top = 22, Width = 260, MaxLength = 50 };
        var clave = new TextBox { Left = 164, Top = 56, Width = 260, UseSystemPasswordChar = true };
        var repetir = new TextBox { Left = 164, Top = 90, Width = 260, UseSystemPasswordChar = true };
        var mensaje = new Label { Left = 20, Top = 124, Width = 404, Height = 42 };
        var guardar = new Button { Text = "Guardar", Left = 236, Top = 175, Width = 90 };
        var cancelar = new Button { Text = "Cancelar", Left = 334, Top = 175, Width = 90, DialogResult = DialogResult.Cancel };
        Controls.AddRange([
            new Label { Text = "Usuario", Left = 20, Top = 25, AutoSize = true },
            new Label { Text = "Nueva contraseña", Left = 20, Top = 59, AutoSize = true },
            new Label { Text = "Repetí la contraseña", Left = 20, Top = 93, AutoSize = true },
            usuario, clave, repetir, mensaje, guardar, cancelar
        ]);
        AcceptButton = guardar;
        CancelButton = cancelar;
        guardar.Click += async (_, _) =>
        {
            string nombre = usuario.Text.Trim();
            string nuevaClave = clave.Text;
            if (nombre.Length == 0 || nuevaClave.Length < 8 || nuevaClave != repetir.Text)
            {
                mensaje.Text = "Completá el usuario y escribí dos veces la misma contraseña, de al menos 8 caracteres.";
                return;
            }

            guardar.Enabled = false;
            cancelar.Enabled = false;
            ControlBox = false;
            try
            {
                byte[] sal = RandomNumberGenerator.GetBytes(16);
                byte[] hash = await Task.Run(() => FrmLogin.CalcularHash(nuevaClave, sal));
                try
                {
                    using var conexion = BeneficiarioRepositorio.CrearConexion();
                    await conexion.OpenAsync();
                    using var comando = conexion.CreateCommand();
                    comando.CommandText = """
                        UPDATE usuarios SET sal = @sal, hash_contrasena = @hash
                        WHERE nombre_usuario = @nombre AND rol = 'Empleado' AND activo = 1
                        """;
                    comando.Parameters.AddWithValue("@sal", sal);
                    comando.Parameters.AddWithValue("@hash", hash);
                    comando.Parameters.AddWithValue("@nombre", nombre);
                    if (await comando.ExecuteNonQueryAsync() == 0)
                    {
                        mensaje.Text = "No se encontró una cuenta activa de empleado con ese usuario.";
                        return;
                    }
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(hash);
                }

                MessageBox.Show(this, "Se guardó la nueva contraseña del empleado.", Text);
                DialogResult = DialogResult.OK;
            }
            catch (MySqlException)
            {
                mensaje.Text = "No se pudo guardar la contraseña. Revisá la conexión a MariaDB y los permisos.";
            }
            finally
            {
                guardar.Enabled = true;
                cancelar.Enabled = true;
                ControlBox = true;
            }
        };
    }
}
