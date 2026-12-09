using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using DesarrolloSocial.Datos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas
{
    internal class FrmLogin : Form
    {
        private static readonly Color AzulOscuro = Color.FromArgb(26, 53, 86);
        private static readonly Color AzulBoton = Color.FromArgb(29, 91, 155);

        private Bitmap? logo;

        public string UsuarioAutenticado { get; private set; } = string.Empty;
        public string RolAutenticado { get; private set; } = string.Empty;

        public FrmLogin(string? perfil = null)
        {
            Text = "Desarrollo Social - Inicio de sesión";
            ClientSize = new Size(440, 390);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;

            Panel encabezado = CrearEncabezado();

            var lblAcceso = new Label
            {
                Text = perfil is null ? "Inicio de sesión" : $"Acceso de {perfil}",
                Location = new Point(24, 132),
                AutoSize = true,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = AzulOscuro
            };

            var lblUsuario = new Label
            {
                Text = "Usuario",
                Location = new Point(24, 175),
                AutoSize = true
            };

            var txtUsuario = new TextBox
            {
                Location = new Point(24, 197),
                Width = 392,
                MaxLength = 50,
                TabIndex = 0
            };

            var lblContrasena = new Label
            {
                Text = "Contraseña",
                Location = new Point(24, 235),
                AutoSize = true
            };

            var txtContrasena = new TextBox
            {
                Location = new Point(24, 257),
                Width = 342,
                UseSystemPasswordChar = true,
                TabIndex = 1
            };

            var btnVerContrasena = new CheckBox
            {
                Location = new Point(374, 255),
                Size = new Size(42, 27),
                Appearance = Appearance.Button,
                Text = "👁",
                TextAlign = ContentAlignment.MiddleCenter,
                AccessibleName = "Mostrar contraseña",
                TabIndex = 2
            };

            btnVerContrasena.CheckedChanged += (sender, e) =>
            {
                bool mostrar = btnVerContrasena.Checked;
                txtContrasena.UseSystemPasswordChar = !mostrar;
                btnVerContrasena.AccessibleName = mostrar
                    ? "Ocultar contraseña"
                    : "Mostrar contraseña";
            };

            var btnEntrar = new Button
            {
                Text = "Entrar",
                Location = new Point(24, 301),
                Size = new Size(125, 36),
                BackColor = AzulBoton,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                TabIndex = 3
            };

            btnEntrar.FlatAppearance.BorderSize = 0;

            var btnVolver = new Button
            {
                Text = perfil is null ? "Salir" : "Volver",
                Location = new Point(159, 301),
                Size = new Size(100, 36),
                DialogResult = DialogResult.Cancel,
                TabIndex = 4
            };

            var lblMensaje = new Label
            {
                Location = new Point(24, 347),
                Size = new Size(392, 36),
                ForeColor = AzulOscuro
            };

            Control[] controlesDeAcceso =
            {
                btnEntrar, txtUsuario, txtContrasena, btnVerContrasena
            };

            async void IniciarSesion(object? sender, EventArgs e)
            {
                string usuario = txtUsuario.Text.Trim();
                string contrasena = txtContrasena.Text;

                if (usuario.Length == 0 || contrasena.Length == 0)
                {
                    lblMensaje.Text = "Completá el usuario y la contraseña.";
                    return;
                }

                btnVerContrasena.Checked = false;
                foreach (Control control in controlesDeAcceso)
                {
                    control.Enabled = false;
                }

                lblMensaje.Text = "Verificando la cuenta…";

                try
                {
                    string? rol = await VerificarCuentaAsync(usuario, contrasena);

                    if (IsDisposed || DialogResult == DialogResult.Cancel)
                    {
                        return;
                    }

                    if (rol is null)
                    {
                        lblMensaje.Text = "Usuario o contraseña incorrectos.";
                        return;
                    }

                    if (perfil is not null && rol != perfil)
                    {
                        lblMensaje.Text =
                            $"La cuenta es de {rol}. Apretá Volver y elegí ese perfil.";
                        return;
                    }

                    UsuarioAutenticado = usuario;
                    RolAutenticado = rol;
                    DialogResult = DialogResult.OK;
                }
                catch (Exception)
                {
                    if (!IsDisposed)
                    {
                        lblMensaje.Text = "No se pudo consultar la cuenta en MariaDB.";
                    }
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        foreach (Control control in controlesDeAcceso)
                        {
                            control.Enabled = true;
                        }

                        txtContrasena.Clear();

                        if (DialogResult == DialogResult.None)
                        {
                            txtContrasena.Focus();
                        }
                    }
                }
            }

            btnEntrar.Click += IniciarSesion;

            Controls.AddRange(new Control[]
            {
                encabezado, lblAcceso, lblUsuario, txtUsuario,
                lblContrasena, txtContrasena, btnVerContrasena,
                btnEntrar, btnVolver, lblMensaje
            });

            AcceptButton = btnEntrar;
            CancelButton = btnVolver;
            ActiveControl = txtUsuario;
        }

        private Panel CrearEncabezado()
        {
            var encabezado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 112,
                BackColor = AzulOscuro
            };

            logo = CargarLogo();
            int izquierdaTitulo = 24;

            if (logo is not null)
            {
                var recuadroLogo = new Panel
                {
                    Location = new Point(24, 15),
                    Size = new Size(104, 82),
                    BackColor = Color.White
                };

                recuadroLogo.Controls.Add(new PictureBox
                {
                    Location = new Point(5, 5),
                    Size = new Size(94, 72),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = logo,
                    AccessibleName = "Logo de la Municipalidad de Guaminí"
                });

                encabezado.Controls.Add(recuadroLogo);
                izquierdaTitulo = 146;
            }

            encabezado.Controls.AddRange(new Control[]
            {
                new Label
                {
                    Text = "Desarrollo Social",
                    Location = new Point(izquierdaTitulo, 27),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 16, FontStyle.Bold),
                    ForeColor = Color.White
                },
                new Label
                {
                    Text = "Municipalidad de Guaminí",
                    Location = new Point(izquierdaTitulo, 63),
                    AutoSize = true,
                    ForeColor = Color.FromArgb(216, 229, 243)
                }
            });

            return encabezado;
        }

        private static Bitmap? CargarLogo()
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, "logo-guamini.png");

            if (!File.Exists(ruta))
            {
                return null;
            }

            using var imagen = Image.FromFile(ruta);
            return new Bitmap(imagen);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                logo?.Dispose();
                logo = null;
            }
        }

        private static async Task<string?> VerificarCuentaAsync(
            string usuario, string contrasena)
        {
            using var conexion = BeneficiarioRepositorio.CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                SELECT rol, sal, hash_contrasena
                FROM usuarios
                WHERE nombre_usuario = @usuario
                  AND activo = 1
                  AND rol IN ('Empleado', 'Administrador')
                LIMIT 1";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@usuario", usuario);

            using var lector = await comando.ExecuteReaderAsync();

            if (!await lector.ReadAsync())
            {
                return null;
            }

            string rol = lector.GetString(0);
            byte[] sal = lector.GetFieldValue<byte[]>(1);
            byte[] hashGuardado = lector.GetFieldValue<byte[]>(2);

            byte[] hashIngresado = await Task.Run(() => CalcularHash(contrasena, sal));

            try
            {
                return CryptographicOperations.FixedTimeEquals(hashIngresado, hashGuardado)
                    ? rol
                    : null;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(hashIngresado);
            }
        }

        internal static byte[] CalcularHash(string contrasena, byte[] sal) =>
            Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, 600000, HashAlgorithmName.SHA256, 32);
    }
}
