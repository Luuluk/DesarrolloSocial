using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace DesarrolloSocial.Datos;

internal static class ConexionMariaDb
{
    private const string Base = "desarrollo_social";
    private static readonly string Archivo = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesarrolloSocialGuamini", "conexion.dat");

    internal static string Cadena { get; private set; } = "";

    internal static bool Preparar(bool cambiar = false, bool instalacion = false)
    {
        MySqlConnectionStringBuilder? opciones = LeerConfiguracion();
        bool guardar = cambiar || instalacion;
        if (cambiar || instalacion)
        {
            opciones = PedirConfiguracion(cambiar ? new MySqlConnectionStringBuilder(Cadena) : opciones);
            if (opciones is null)
                return false;
        }

        while (true)
        {
            if (opciones is null)
            {
                opciones = PedirConfiguracion();
                if (opciones is null)
                    return false;

                guardar = true;
            }

            try
            {
                Inicializar(opciones, instalacion);
                opciones.Database = Base;
                Cadena = opciones.ConnectionString;
            }
            catch (Exception error) when (error is MySqlException or TimeoutException)
            {
                string detalle = error is MySqlException { Number: 1044 or 1045 or 1142 }
                    ? "Revisá las credenciales y los permisos sobre desarrollo_social."
                    : "Comprobá que el servicio MariaDB esté iniciado y que el puerto sea correcto.";
                if (MessageBox.Show($"{detalle}\n\n{error.Message}", "Conexión a MariaDB",
                    MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry)
                    return false;

                opciones = PedirConfiguracion(opciones);
                if (opciones is null)
                    return false;

                guardar = true;
                continue;
            }

            if (guardar)
            {
                try
                {
                    GuardarConfiguracion(Cadena);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or CryptographicException)
                {
                    MessageBox.Show(instalacion
                            ? "Windows no pudo guardar la conexión. Revisá los permisos de tu perfil y volvé a instalar."
                            : "La aplicación funciona, pero Windows no pudo guardar la conexión. Se pedirá nuevamente al abrirla.",
                        "Configuración de MariaDB", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    if (instalacion)
                        return false;
                }
            }

            return true;
        }
    }

    private static void Inicializar(MySqlConnectionStringBuilder opciones, bool instalacion)
    {
        var servidor = new MySqlConnectionStringBuilder(opciones.ConnectionString)
        {
            Database = "",
            AllowUserVariables = true
        };
        using var conexion = new MySqlConnection(servidor.ConnectionString);
        conexion.Open();

        object? Ejecutar(string sql)
        {
            using var comando = new MySqlCommand(sql, conexion);
            return comando.ExecuteScalar();
        }

        if (Convert.ToInt32(Ejecutar("SELECT GET_LOCK('desarrollo_social.inicializar', 15)")) != 1)
            throw new TimeoutException("La base está siendo preparada por otra instancia. Volvé a intentar.");

        try
        {
            long tablas = Convert.ToInt64(Ejecutar("""
                SELECT COUNT(*) FROM information_schema.TABLES
                WHERE TABLE_SCHEMA = 'desarrollo_social' AND TABLE_NAME IN
                  ('beneficiarios', 'localidades', 'tipos_ayuda', 'solicitudes', 'entregas_ayuda', 'usuarios')
                """));

            if (instalacion || tablas < 6)
            {
                EjecutarRecurso("EsquemaInicial.sql", conexion);
                EjecutarRecurso("CrearUsuariosDemo.sql", conexion);
                EjecutarRecurso("CargarDatosDemo.sql", conexion);
            }
        }
        finally
        {
            Ejecutar("SELECT RELEASE_LOCK('desarrollo_social.inicializar')");
        }
    }

    private static void EjecutarRecurso(string nombre, MySqlConnection conexion)
    {
        using var recurso = typeof(ConexionMariaDb).Assembly.GetManifestResourceStream(nombre)!;
        using var lector = new StreamReader(recurso);
        using var comando = new MySqlCommand(lector.ReadToEnd(), conexion);
        comando.ExecuteNonQuery();
    }

    private static MySqlConnectionStringBuilder? LeerConfiguracion()
    {
        if (!File.Exists(Archivo))
            return null;

        try
        {
            byte[] datos = ProtectedData.Unprotect(File.ReadAllBytes(Archivo), null, DataProtectionScope.CurrentUser);
            return new MySqlConnectionStringBuilder(Encoding.UTF8.GetString(datos));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or CryptographicException or ArgumentException)
        {
            return null;
        }
    }

    private static void GuardarConfiguracion(string cadena)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Archivo)!);
        string temporal = Archivo + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(temporal, ProtectedData.Protect(Encoding.UTF8.GetBytes(cadena), null, DataProtectionScope.CurrentUser));
            File.Move(temporal, Archivo, overwrite: true);
        }
        finally
        {
            File.Delete(temporal);
        }
    }

    private static MySqlConnectionStringBuilder? PedirConfiguracion(MySqlConnectionStringBuilder? anterior = null)
    {
        using var ventana = new Form
        {
            Text = "Conectar a MariaDB",
            StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(438, 205),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var usuario = new TextBox { Text = anterior?.UserID ?? "root", Location = new Point(138, 54), Width = 274 };
        var puerto = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = anterior?.Port ?? 3306, Location = new Point(138, 87) };
        var clave = new TextBox { UseSystemPasswordChar = true, Text = anterior?.Password ?? "", Location = new Point(138, 120), Width = 274 };
        var aceptar = new Button { Text = "Conectar", Location = new Point(231, 164), Width = 85 };
        var cancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Location = new Point(327, 164), Width = 85 };
        aceptar.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(usuario.Text))
            {
                MessageBox.Show(ventana, "Ingresá el usuario de la conexión en DBeaver.", ventana.Text);
                usuario.Focus();
                return;
            }
            ventana.DialogResult = DialogResult.OK;
        };

        ventana.Controls.AddRange(new Control[]
        {
            new Label { Text = "Usá los datos de tu conexión local a MariaDB en DBeaver.", Location = new Point(16, 16), AutoSize = true },
            new Label { Text = "Usuario", Location = new Point(16, 57), AutoSize = true },
            new Label { Text = "Puerto", Location = new Point(16, 90), AutoSize = true },
            new Label { Text = "Contraseña", Location = new Point(16, 123), AutoSize = true },
            usuario, puerto, clave, aceptar, cancelar
        });
        ventana.AcceptButton = aceptar;
        ventana.CancelButton = cancelar;
        ventana.ActiveControl = clave;

        return ventana.ShowDialog() == DialogResult.OK
            ? new MySqlConnectionStringBuilder
            {
                Server = "127.0.0.1",
                Port = (uint)puerto.Value,
                UserID = usuario.Text.Trim(),
                Password = clave.Text,
                ConnectionTimeout = 5
            }
            : null;
    }
}
