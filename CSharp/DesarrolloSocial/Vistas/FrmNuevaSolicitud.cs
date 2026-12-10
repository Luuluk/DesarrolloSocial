using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;
using DesarrolloSocial.Controladores;

namespace DesarrolloSocial.Vistas
{
    internal sealed class FrmNuevaSolicitud : Form
    {
        internal bool CreoBeneficiario { get; private set; }

        public FrmNuevaSolicitud(Beneficiario? preseleccionado = null)
        {
            Text = "Nueva solicitud";
            ClientSize = new Size(650, 465);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var repo = new BeneficiarioRepositorio();
            var controlador = new SolicitudesControlador(repo);
            var personas = new List<Beneficiario>();
            var buscar = new TextBox { Left = 20, Top = 42, Width = 430, Enabled = false, PlaceholderText = "Apellido, nombre o DNI" };
            var crear = new Button { Left = 460, Top = 39, Width = 165, Height = 29, Text = "Crear beneficiario" };
            var resultados = new ListBox { Left = 20, Top = 73, Width = 605, Height = 92, FormattingEnabled = true };
            var datos = Etiqueta("", 174);
            datos.AutoSize = false;
            datos.Width = 605;
            var tipo = new ComboBox
            {
                Left = 20,
                Top = 225,
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = nameof(TipoAyuda.Nombre)
            };
            var tieneMonto = new CheckBox { Left = 333, Top = 225, Width = 175, Text = "El monto está definido" };
            var monto = new TextBox { Left = 515, Top = 225, Width = 110, MaxLength = 12, PlaceholderText = "Solo números" };
            var etiquetaMonto = Etiqueta("Marcá la casilla para ingresar el monto", 203);
            etiquetaMonto.Left = 333;
            var descripcion = new TextBox
            {
                Left = 20,
                Top = 280,
                Width = 605,
                Height = 108,
                Multiline = true,
                MaxLength = 500,
                ScrollBars = ScrollBars.Vertical
            };
            var guardar = new Button
            {
                Left = 20,
                Top = 405,
                Width = 158,
                Height = 35,
                Text = "Registrar solicitud",
                Enabled = false
            };

            bool guardando = false;
            void ActualizarMonto()
            {
                bool monetaria = tipo.SelectedItem is TipoAyuda ayuda && EsMonetaria(ayuda.Nombre);
                etiquetaMonto.Visible = tieneMonto.Visible = monto.Visible = monetaria;
                monto.Enabled = monetaria && tieneMonto.Checked && !guardando;
            }

            void ActualizarResultados(Beneficiario? elegir = null)
            {
                string filtro = buscar.Text.Trim();
                var visibles = personas.Where(p =>
                    $"{p.Apellido} {p.Nombre}".Contains(filtro, StringComparison.CurrentCultureIgnoreCase) ||
                    $"{p.Nombre} {p.Apellido}".Contains(filtro, StringComparison.CurrentCultureIgnoreCase) ||
                    p.Dni.Contains(filtro)).ToList();
                resultados.DataSource = visibles;
                resultados.SelectedItem = elegir;
                crear.Enabled = !guardando && preseleccionado is null;
                if (visibles.Count == 0)
                    datos.Text = "No se encontró un beneficiario. Podés crearlo desde este formulario.";
            }

            resultados.Format += (s, e) =>
            {
                if (e.ListItem is Beneficiario p) e.Value = $"{p.Apellido}, {p.Nombre} · DNI {p.Dni}";
            };
            resultados.SelectedIndexChanged += (s, e) =>
            {
                datos.Text = resultados.SelectedItem is Beneficiario p
                    ? $"{p.Nombre} {p.Apellido} · DNI {p.Dni} · {p.Localidad}"
                    : "Seleccioná una persona del listado.";
                guardar.Enabled = !guardando && resultados.SelectedItem is Beneficiario && tipo.Items.Count > 0;
            };
            buscar.TextChanged += (s, e) => ActualizarResultados();
            tipo.SelectedIndexChanged += (s, e) => ActualizarMonto();
            tieneMonto.CheckedChanged += (s, e) => ActualizarMonto();
            crear.Click += (s, e) =>
            {
                using var ventana = new FrmCrearBeneficiario();
                if (ventana.ShowDialog(this) != DialogResult.OK || ventana.BeneficiarioCreado is not { } persona)
                    return;
                CreoBeneficiario = true;
                personas.Add(persona);
                buscar.Clear();
                ActualizarResultados(persona);
            };
            FormClosing += (s, e) => e.Cancel = guardando;
            Shown += async (s, e) =>
            {
                try
                {
                    if (preseleccionado is null)
                        personas.AddRange(await repo.ListarAsync());
                    var tipos = await repo.ListarTiposAyudaAsync();
                    if (IsDisposed) return;
                    tipo.DataSource = tipos;
                    tipo.SelectedIndex = -1;
                    buscar.Enabled = preseleccionado is null;
                    if (preseleccionado is null)
                        ActualizarResultados();
                    else
                    {
                        guardar.Enabled = tipos.Count > 0;
                        tipo.Focus();
                    }
                    ActualizarMonto();
                }
                catch (Exception ex)
                {
                    if (!IsDisposed) AvisoVisual.Mostrar(this, "No se pudieron cargar los datos", ex.Message);
                }
            };
            guardar.Click += async (s, e) =>
            {
                if (guardando || (preseleccionado ?? resultados.SelectedItem as Beneficiario) is not Beneficiario persona ||
                    tipo.SelectedItem is not TipoAyuda ayuda || string.IsNullOrWhiteSpace(descripcion.Text))
                {
                    AvisoVisual.Mostrar(this, "Faltan datos", "Elegí una persona y un tipo de ayuda, y escribí la descripción.");
                    return;
                }

                decimal? pesos = null;
                if (EsMonetaria(ayuda.Nombre) && tieneMonto.Checked)
                {
                    if (!decimal.TryParse(monto.Text.Trim(), NumberStyles.None,
                        CultureInfo.InvariantCulture, out var valor) || valor <= 0)
                    {
                        AvisoVisual.Mostrar(this, "Revisá el monto", "Ingresá pesos enteros, sin puntos ni comas.");
                        return;
                    }
                    pesos = valor;
                }

                guardando = true;
                guardar.Enabled = crear.Enabled = buscar.Enabled = resultados.Enabled = tipo.Enabled =
                    descripcion.Enabled = tieneMonto.Enabled = monto.Enabled = false;
                try
                {
                    await controlador.RegistrarSolicitudAsync(
                        persona.Id, ayuda.Id, descripcion.Text.Trim(), pesos);
                    AvisoVisual.Mostrar(this, "Solicitud registrada",
                        $"La solicitud de {persona.Nombre} {persona.Apellido} quedó pendiente.");
                    guardando = false;
                    DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    AvisoVisual.Mostrar(this, "No se pudo registrar", ex.Message);
                }
                finally
                {
                    guardando = false;
                    if (!IsDisposed)
                    {
                        guardar.Enabled = resultados.Enabled = tipo.Enabled = descripcion.Enabled = tieneMonto.Enabled = true;
                        buscar.Enabled = crear.Enabled = preseleccionado is null;
                        ActualizarMonto();
                    }
                }
            };
            var beneficiario = Etiqueta("Beneficiario", 20);
            var etiquetaTipo = Etiqueta("Tipo de ayuda", 203);
            var etiquetaDescripcion = Etiqueta("Descripción de la solicitud", 257);
            if (preseleccionado is null)
            {
                Controls.AddRange(new Control[] { buscar, crear, resultados });
            }
            else
            {
                datos.Text = $"{preseleccionado.Nombre} {preseleccionado.Apellido} · DNI {preseleccionado.Dni} · {preseleccionado.Localidad}";
                datos.Top = 43;
                var campos = new Control[] { etiquetaTipo, tipo, etiquetaMonto, tieneMonto, monto,
                    etiquetaDescripcion, descripcion, guardar };
                foreach (var campo in campos) campo.Top -= 113;
                ClientSize = new Size(ClientSize.Width, ClientSize.Height - 113);
                Disposed += (s, e) =>
                {
                    buscar.Dispose();
                    crear.Dispose();
                    resultados.Dispose();
                };
            }
            Controls.AddRange(new Control[] { beneficiario, datos, etiquetaTipo, tipo, etiquetaMonto,
                tieneMonto, monto, etiquetaDescripcion, descripcion, guardar });
            NavegacionTeclado.Ordenar(buscar, resultados, crear, tipo, tieneMonto, monto, descripcion, guardar);
            AcceptButton = guardar;
            crear.Enabled = false;
            ActualizarMonto();
        }

        private static bool EsMonetaria(string nombre) => nombre is "Económica" or "Subsidio";
        private static Label Etiqueta(string texto, int arriba) =>
            new() { Text = texto, Left = 20, Top = arriba, AutoSize = true };
    }
}
