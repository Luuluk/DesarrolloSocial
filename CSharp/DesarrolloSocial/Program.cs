using System;
using System.Drawing;
using System.Windows.Forms;
using DesarrolloSocial.Vistas;
using DesarrolloSocial.Datos;

namespace DesarrolloSocial
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            if (args.Length == 1 && args[0] == "--configurar-instalacion")
                return ConexionMariaDb.Preparar(instalacion: true) ? 0 : 1;

            using var tema = new TemaVisual();

            if (!ConexionMariaDb.Preparar())
                return 1;

            while (true)
            {
                var acceso = ElegirAcceso();

                if (acceso is null)
                {
                    return 0;
                }

                var (usuario, rol) = acceso.Value;
                bool esAdministrador = rol == "Administrador";

                using var principal = new FrmPrincipal(rol)
                {
                    Text = $"Desarrollo Social - {usuario} ({rol})"
                };

                bool cerrarSesion = false;

                var menu = new MenuStrip();
                var solicitudes = CrearOpcionMenu("Solicitudes");
                var reportes = CrearOpcionMenu("Reportes");
                var cerrar = CrearOpcionMenu("Cerrar sesión");

                solicitudes.Click += (sender, e) =>
                {
                    using var ventana = new FrmSolicitudes(esAdministrador);
                    ventana.ShowDialog(principal);
                };

                reportes.Click += (sender, e) =>
                {
                    using var ventana = new FrmReportes(esAdministrador: esAdministrador);
                    ventana.ShowDialog(principal);
                };

                cerrar.Click += (sender, e) =>
                {
                    if (AvisoVisual.Mostrar(principal, "Cerrar sesión", "¿Querés cerrar la sesión?", confirmar: true))
                    {
                        cerrarSesion = true;
                        principal.Close();
                    }
                };

                menu.Items.AddRange(new ToolStripItem[] { solicitudes, reportes, cerrar });
                if (esAdministrador)
                {
                    var cambiarClave = CrearOpcionMenu("Cambiar clave de empleado");
                    cambiarClave.Click += (_, _) =>
                    {
                        using var ventana = new FrmCambiarClaveEmpleado();
                        ventana.ShowDialog(principal);
                    };
                    menu.Items.Insert(2, cambiarClave);
                }

                foreach (ToolStripItem accion in menu.Items)
                    accion.Margin = new Padding(3, 2, 3, 2);

                principal.MainMenuStrip = menu;
                principal.Controls.Add(menu);
                menu.SendToBack();

                Application.Run(principal);

                if (!cerrarSesion)
                {
                    return 0;
                }
            }
        }

        private static ToolStripMenuItem CrearOpcionMenu(string texto)
        {
            return new ToolStripMenuItem(texto)
            {
                Name = "AccionPrincipal",
                Padding = new Padding(19, 7, 19, 7)
            };
        }

        private static (string Usuario, string Rol)? ElegirAcceso()
        {
            while (true)
            {
                string? perfil = ElegirPerfil();

                if (perfil is null)
                {
                    return null;
                }

                using var login = new FrmLogin(perfil);

                if (login.ShowDialog() == DialogResult.OK)
                {
                    return (login.UsuarioAutenticado, login.RolAutenticado);
                }
            }
        }

        private static string? ElegirPerfil()
        {
            using var selector = new Form
            {
                Name = "SelectorPerfil",
                Text = "Desarrollo Social - Elegir perfil",
                StartPosition = FormStartPosition.CenterScreen,
                ClientSize = new Size(460, 255),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = TemaVisual.Fondo
            };

            using var fuenteTitulo = new Font("Segoe UI", 16, FontStyle.Bold);

            var encabezado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = TemaVisual.AzulOscuro
            };

            encabezado.Controls.AddRange(new Control[]
            {
                new Label
                {
                    Text = "Desarrollo Social",
                    Location = new Point(24, 13),
                    Font = fuenteTitulo,
                    ForeColor = Color.White,
                    AutoSize = true
                },
                new Label
                {
                    Text = "Municipalidad de Guaminí",
                    Location = new Point(26, 48),
                    ForeColor = Color.FromArgb(216, 231, 240),
                    AutoSize = true
                }
            });

            var lblPerfil = new Label
            {
                Text = "Elegí el perfil con el que vas a ingresar",
                Location = new Point(24, 103),
                ForeColor = TemaVisual.Texto,
                AutoSize = true
            };

            var btnEmpleado = new Button
            {
                Text = "Empleado",
                Location = new Point(24, 139),
                Size = new Size(194, 55),
                DialogResult = DialogResult.Yes
            };

            var btnAdministrador = new Button
            {
                Text = "Administrador",
                Location = new Point(238, 139),
                Size = new Size(198, 55),
                DialogResult = DialogResult.No
            };

            var btnConexion = new Button
            {
                Text = "Configurar conexión",
                Location = new Point(24, 208),
                Size = new Size(165, 30)
            };
            btnConexion.Click += (_, _) => ConexionMariaDb.Preparar(cambiar: true);

            selector.Controls.AddRange(new Control[]
            {
                encabezado, lblPerfil, btnEmpleado, btnAdministrador, btnConexion
            });

            return selector.ShowDialog() switch
            {
                DialogResult.Yes => "Empleado",
                DialogResult.No => "Administrador",
                _ => null
            };
        }
    }
}
