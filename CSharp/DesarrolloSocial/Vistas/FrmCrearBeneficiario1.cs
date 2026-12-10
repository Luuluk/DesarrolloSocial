using System;
using System.Drawing;
using System.IO;
using System.Linq;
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
            ClientSize = new Size(520, 500);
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
                RowCount = 9
            };
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var avisos = new AvisosCamposBeneficiario();
            void Campo(string texto, Control control, int fila, string? propiedad = null)
            {
                tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, propiedad is null ? 36 : 51));
                tabla.Controls.Add(new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left }, 0, fila);
                var celda = new Panel { Dock = DockStyle.Fill, TabIndex = fila, TabStop = false };
                control.Dock = propiedad is null ? DockStyle.Fill : DockStyle.Top;
                celda.Controls.Add(control);
                if (propiedad is not null)
                {
                    var aviso = avisos.Asociar(propiedad, control);
                    aviso.Dock = DockStyle.Bottom;
                    aviso.Height = 17;
                    celda.Controls.Add(aviso);
                }
                tabla.Controls.Add(celda, 1, fila);
            }
            var dni = new TextBox { MaxLength = 20, PlaceholderText = "Hasta 8 dígitos" };
            var nombre = new TextBox { MaxLength = 100 };
            var apellido = new TextBox { MaxLength = 100 };
            var localidad = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = nameof(Localidad.Nombre)
            };
            var domicilio = new TextBox { MaxLength = 150 };
            var telefono = new TextBox { MaxLength = 30, PlaceholderText = "10 dígitos con código de área" };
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
            Campo("DNI", dni, 0, nameof(Beneficiario.Dni));
            Campo("Nombre", nombre, 1, nameof(Beneficiario.Nombre));
            Campo("Apellido", apellido, 2, nameof(Beneficiario.Apellido));
            Campo("Localidad", localidad, 3, nameof(Beneficiario.Localidad));
            Campo("Domicilio", domicilio, 4, nameof(Beneficiario.Domicilio));
            Campo("Teléfono", telefono, 5, nameof(Beneficiario.Telefono));
            Campo("Correo", correo, 6, nameof(Beneficiario.CorreoElectronico));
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
                var elegida = localidad.SelectedItem as Localidad;
                var persona = new Beneficiario
                {
                    Dni = dni.Text.Trim(),
                    Nombre = nombre.Text,
                    Apellido = apellido.Text.Trim(),
                    LocalidadId = elegida?.Id,
                    Localidad = elegida?.Nombre ?? "Sin asignar",
                    Domicilio = domicilio.Text.Trim(),
                    Telefono = telefono.Text.Trim(),
                    CorreoElectronico = correo.Text.Trim(),
                    Foto = foto
                };
                if (avisos.Mostrar(ValidacionBeneficiario.Revisar(persona)))
                    return;
                if (!AvisoVisual.Mostrar(this, "Confirmar DNI",
                    $"Verificá que el DNI {persona.Dni} corresponda a {persona.Nombre} {persona.Apellido}.", true))
                {
                    dni.Focus();
                    return;
                }

                guardando = true;
                tabla.Enabled = false;
                try
                {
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
