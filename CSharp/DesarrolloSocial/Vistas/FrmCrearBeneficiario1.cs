using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Windows.Forms;
using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas
{
    internal sealed class FrmCrearBeneficiario : Form
    {
        internal Beneficiario? BeneficiarioCreado { get; private set; }

        public FrmCrearBeneficiario()
        {
            Text = "Crear beneficiario";
            ClientSize = new Size(520, 445);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var repo = new BeneficiarioRepositorio();
            var tabla = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22),
                ColumnCount = 2,
                RowCount = 10
            };
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Campo(string texto, Control control, int fila)
            {
                tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
                tabla.Controls.Add(new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left }, 0, fila);
                control.Dock = DockStyle.Fill;
                control.TabIndex = fila;
                tabla.Controls.Add(control, 1, fila);
            }
            var dni = new TextBox { MaxLength = 20 };
            var nombre = new TextBox { MaxLength = 100 };
            var apellido = new TextBox { MaxLength = 100 };
            var localidad = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = nameof(Localidad.Nombre)
            };
            var domicilio = new TextBox { MaxLength = 150 };
            var telefono = new TextBox { MaxLength = 30 };
            var correo = new TextBox { MaxLength = 254 };
            byte[]? foto = null;
            var btnFoto = new Button { Text = "Adjuntar foto carnet" };
            btnFoto.Click += (s, e) =>
            {
                if (ElegirFoto(this) is byte[] elegida)
                {
                    foto = elegida;
                    btnFoto.Text = "Foto adjunta · cambiar";
                }
            };
            Campo("DNI", dni, 0);
            Campo("Nombre", nombre, 1);
            Campo("Apellido", apellido, 2);
            Campo("Localidad", localidad, 3);
            Campo("Domicilio", domicilio, 4);
            Campo("Teléfono", telefono, 5);
            Campo("Correo", correo, 6);
            Campo("Foto opcional", btnFoto, 7);

            var guardar = new Button { Text = "Crear beneficiario", Enabled = false };
            Campo("", guardar, 8);
            Controls.Add(tabla);
            AcceptButton = guardar;

            bool guardando = false;
            FormClosing += (s, e) => e.Cancel = guardando;
            Shown += async (s, e) =>
            {
                try
                {
                    var localidades = await repo.ListarLocalidadesAsync();
                    if (IsDisposed) return;
                    localidad.DataSource = localidades;
                    localidad.SelectedIndex = -1;
                    guardar.Enabled = localidades.Count > 0;
                }
                catch (Exception ex)
                {
                    if (!IsDisposed) AvisoVisual.Mostrar(this, "Localidades", ex.Message);
                }
            };
            guardar.Click += async (s, e) =>
            {
                string numero = dni.Text.Trim();
                string email = correo.Text.Trim();
                if (numero.Length == 0 || numero.Any(c => c < '0' || c > '9'))
                {
                    AvisoVisual.Mostrar(this, "Revisá el DNI", "Ingresá solo números, sin puntos ni comas.");
                    dni.Focus();
                    return;
                }
                if (string.IsNullOrWhiteSpace(nombre.Text) || string.IsNullOrWhiteSpace(apellido.Text)
                    || localidad.SelectedItem is not Localidad elegida)
                {
                    AvisoVisual.Mostrar(this, "Faltan datos", "Completá nombre, apellido y localidad.");
                    return;
                }
                if (email.Length > 0 && (!MailAddress.TryCreate(email, out var direccion) ||
                    !string.Equals(direccion.Address, email, StringComparison.OrdinalIgnoreCase)))
                {
                    AvisoVisual.Mostrar(this, "Revisá el correo", "Ingresá un correo válido o dejalo vacío.");
                    return;
                }
                if (!AvisoVisual.Mostrar(this, "Confirmar DNI",
                    $"Verificá que el DNI {numero} corresponda a {nombre.Text.Trim()} {apellido.Text.Trim()}.", true))
                {
                    dni.Focus();
                    return;
                }

                guardando = true;
                tabla.Enabled = false;
                try
                {
                    var persona = new Beneficiario
                    {
                        Dni = numero,
                        Nombre = nombre.Text.Trim(),
                        Apellido = apellido.Text.Trim(),
                        LocalidadId = elegida.Id,
                        Localidad = elegida.Nombre,
                        Domicilio = domicilio.Text.Trim(),
                        Telefono = telefono.Text.Trim(),
                        CorreoElectronico = email,
                        Foto = foto
                    };
                    await repo.GuardarAsync(persona);
                    BeneficiarioCreado = persona;
                    guardando = false;
                    DialogResult = DialogResult.OK;
                }
                catch (MySqlException ex) when (ex.Number == 1062)
                {
                    AvisoVisual.Mostrar(this, "DNI repetido", "Ya existe un beneficiario con ese DNI.");
                }
                catch (Exception ex)
                {
                    AvisoVisual.Mostrar(this, "No se pudo guardar", ex.Message);
                }
                finally
                {
                    guardando = false;
                    if (!IsDisposed) tabla.Enabled = true;
                }
            };
        }

        internal static byte[]? ElegirFoto(Form origen)
        {
            using var selector = new OpenFileDialog { Filter = "Fotos (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
            if (selector.ShowDialog(origen) != DialogResult.OK) return null;

            try
            {
                using var archivo = File.OpenRead(selector.FileName);
                if (archivo.Length > 2_000_000)
                    throw new InvalidOperationException("Elegí una foto de hasta 2 MB.");
                using var memoria = new MemoryStream();
                archivo.CopyTo(memoria);
                memoria.Position = 0;
                using var imagen = Image.FromStream(memoria, true, true);
                if (imagen.Width > 2400 || imagen.Height > 2400)
                    throw new InvalidOperationException("La foto debe medir hasta 2400 × 2400 píxeles.");
                return memoria.ToArray();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or ArgumentException or InvalidOperationException)
            {
                AvisoVisual.Mostrar(origen, "Foto inválida", ex.Message);
                return null;
            }
        }
    }
}
