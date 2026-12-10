using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DesarrolloSocial.Vistas
{
    internal sealed class TemaVisual : IDisposable
    {
        internal static readonly Color AzulOscuro = Color.FromArgb(16, 43, 62);
        internal static readonly Color Azul = Color.FromArgb(0, 91, 148);
        internal static readonly Color Fondo = Color.FromArgb(243, 247, 250);
        internal static readonly Color Texto = Color.FromArgb(27, 47, 63);

        private const string RutaPreferencias = @"Software\DesarrolloSocial";
        private const string NombrePreferencia = "TemaOscuro";
        private const string NombreBotonTema = "BotonTema";

        private readonly HashSet<Form> ventanas = new();
        private readonly Bitmap? logo;
        private bool oscuro;

        private Color FondoVentana => oscuro ? Color.FromArgb(16, 24, 36) : Fondo;
        private Color Superficie => oscuro ? Color.FromArgb(24, 36, 51) : Color.White;
        private Color TextoPrincipal => oscuro ? Color.FromArgb(236, 244, 250) : Texto;
        private Color TextoSuave => oscuro
            ? Color.FromArgb(167, 186, 203)
            : Color.FromArgb(75, 98, 115);
        private Color Borde => oscuro
            ? Color.FromArgb(43, 60, 78)
            : Color.FromArgb(224, 232, 239);
        private Color Seleccion => oscuro
            ? Color.FromArgb(35, 58, 78)
            : Color.FromArgb(222, 240, 250);
        private Color CabeceraTabla => oscuro
            ? Color.FromArgb(29, 44, 61)
            : Color.FromArgb(233, 241, 247);

        public TemaVisual()
        {
            oscuro = LeerPreferencia();
            logo = CargarLogo();
            Application.Idle += PrepararVentanas;
        }

        private void PrepararVentanas(object? sender, EventArgs e)
        {
            foreach (Form ventana in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (!ventana.Visible || !ventanas.Add(ventana))
                {
                    continue;
                }

                ventana.Disposed += QuitarVentana;

                if (ventana is FrmPrincipal)
                {
                    PrepararEncabezadoPrincipal(ventana);

                }

                if (ventana.Name == "SelectorPerfil" && logo is not null &&
                    ventana.Controls.OfType<Panel>().FirstOrDefault(EsEncabezado) is { } perfil)
                {
                    perfil.Controls.Add(new PictureBox
                    {
                        Image = logo,
                        SizeMode = PictureBoxSizeMode.Zoom,
                        Location = new Point(24, 12),
                        Size = new Size(85, 58),
                        AccessibleName = "Logo de la Municipalidad de Guaminí"
                    });
                    foreach (var etiqueta in perfil.Controls.OfType<Label>())
                        etiqueta.Left += 104;
                }

                AgregarBarraDeTema(ventana);

                foreach (DataGridView grilla in BuscarGrillas(ventana))
                {
                    grilla.CellPainting += DibujarAccion;
                }

                AplicarVentana(ventana);
            }
        }

        private void AgregarBarraDeTema(Form ventana)
        {
            const int altoBarra = 44;
            Size tamañoOriginal = ventana.ClientSize;
            Size minimoOriginal = ventana.MinimumSize;

            var contenido = new Panel
            {
                Dock = DockStyle.Fill,
                Size = tamañoOriginal,
                BindingContext = ventana.BindingContext
            };
            var barra = new MenuStrip
            {
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = altoBarra,
                TabStop = true
            };
            if (ventana is not FrmPrincipal)
            {
                var volver = new ToolStripMenuItem("‹ Volver")
                {
                    Padding = new Padding(12, 5, 12, 5)
                };
                volver.Click += (sender, e) => ventana.Close();
                barra.Items.Add(volver);

                if (logo is not null && ventana is not FrmLogin && ventana.Name != "SelectorPerfil")
                {
                    barra.ImageScalingSize = new Size(39, 31);
                    barra.Items.Add(new ToolStripLabel
                    {
                        Image = logo,
                        ToolTipText = "Municipalidad de Guaminí",
                        Margin = new Padding(8, 0, 8, 0)
                    });
                }
            }
            if (ventana is FrmPrincipal or FrmCrearBeneficiario or FrmNuevaSolicitud or FrmFichaBeneficiario)
                AgregarBotonTema(barra);

            Control[] controles = ventana.Controls.Cast<Control>().ToArray();
            ventana.SuspendLayout();
            contenido.SuspendLayout();

            try
            {
                contenido.Controls.AddRange(controles);
                ventana.Controls.Add(contenido);
                ventana.Controls.Add(barra);

                if (!minimoOriginal.IsEmpty)
                {
                    ventana.MinimumSize = new Size(
                        minimoOriginal.Width, minimoOriginal.Height + altoBarra);
                }

                if (ventana.WindowState == FormWindowState.Normal)
                {
                    ventana.ClientSize = new Size(
                        tamañoOriginal.Width, tamañoOriginal.Height + altoBarra);
                }
            }
            finally
            {
                ventana.ResumeLayout(true);
                contenido.ResumeLayout(true);
            }
        }

        private void AgregarBotonTema(MenuStrip? menu)
        {
            if (menu is null || menu.Items.ContainsKey(NombreBotonTema))
            {
                return;
            }

            var botonTema = new ToolStripMenuItem
            {
                Name = NombreBotonTema,
                Text = "☾  Tema oscuro",
                Alignment = ToolStripItemAlignment.Right,
                Overflow = ToolStripItemOverflow.Never,
                Padding = new Padding(14, 6, 14, 6),
                Margin = new Padding(8, 2, 8, 2),
                AccessibleRole = AccessibleRole.PushButton
            };

            botonTema.Click += (sender, e) =>
            {
                oscuro = !oscuro;
                GuardarPreferencia();

                foreach (Form ventana in ventanas.ToArray())
                {
                    if (!ventana.IsDisposed)
                    {
                        AplicarVentana(ventana);
                    }
                }
            };

            menu.ShowItemToolTips = true;
            menu.Items.Add(botonTema);
        }

        private void AplicarVentana(Form ventana)
        {
            ventana.SuspendLayout();

            try
            {
                AplicarControl(ventana);
            }
            finally
            {
                ventana.ResumeLayout(true);
            }
        }

        private void AplicarControl(Control control)
        {
            switch (control)
            {
                case Form formulario:
                    formulario.BackColor = FondoVentana;
                    formulario.ForeColor = TextoPrincipal;
                    break;

                case Panel encabezado when EsEncabezado(encabezado):
                    EstilizarEncabezado(encabezado);
                    break;

                case Label aviso when aviso.Name == AvisosCamposBeneficiario.NombreEtiqueta:
                    aviso.ForeColor = oscuro ? Color.LightCoral : Color.Firebrick;
                    break;

                case Label etiqueta when etiqueta.Parent is not Panel padre ||
                                         !EsEncabezado(padre):
                    etiqueta.ForeColor = TextoPrincipal;
                    break;

                case Panel grafico when grafico.Name == "GraficoReportes":
                    grafico.BackColor = Superficie;
                    grafico.ForeColor = TextoPrincipal;
                    grafico.Invalidate();
                    break;

                case DataGridView grilla:
                    EstilizarGrilla(grilla);
                    break;

                case Button boton:
                    EstilizarBoton(boton);
                    break;

                case TextBox campo:
                    campo.BorderStyle = BorderStyle.FixedSingle;
                    campo.BackColor = Superficie;
                    campo.ForeColor = TextoPrincipal;
                    break;

                case ComboBox selector:
                    selector.FlatStyle = FlatStyle.Flat;
                    selector.BackColor = Superficie;
                    selector.ForeColor = TextoPrincipal;
                    break;

                case DateTimePicker fecha:
                    fecha.CalendarMonthBackground = Superficie;
                    fecha.CalendarForeColor = TextoPrincipal;
                    fecha.CalendarTitleBackColor = Azul;
                    fecha.CalendarTitleForeColor = Color.White;
                    break;

                case ListBox lista:
                    lista.BackColor = Superficie;
                    lista.ForeColor = TextoPrincipal;
                    break;

                case NumericUpDown numero:
                    numero.BackColor = Superficie;
                    numero.ForeColor = TextoPrincipal;
                    break;

                case GroupBox grupo:
                    grupo.BackColor = Superficie;
                    grupo.ForeColor = TextoPrincipal;
                    break;

                case CheckBox ojo when ojo.Appearance == Appearance.Button:
                    ojo.FlatStyle = FlatStyle.Flat;
                    ojo.BackColor = Superficie;
                    ojo.ForeColor = TextoPrincipal;
                    ojo.FlatAppearance.BorderColor = Borde;
                    ojo.FlatAppearance.CheckedBackColor = Seleccion;
                    break;

                case MenuStrip menu:
                    EstilizarMenu(menu);
                    break;
            }

            foreach (Control hijo in control.Controls)
            {
                AplicarControl(hijo);
            }
        }

        private void EstilizarMenu(MenuStrip menu)
        {
            menu.BackColor = Superficie;
            menu.ForeColor = TextoPrincipal;
            menu.Padding = new Padding(14, 4, 4, 4);
            menu.Renderer = new EstiloMenu(Superficie, Seleccion, Borde);

            EstilizarOpciones(menu.Items);

            if (menu.Items[NombreBotonTema] is ToolStripMenuItem botonTema)
            {
                string accion = oscuro
                    ? "Cambiar a tema claro"
                    : "Cambiar a tema oscuro";

                botonTema.Text = oscuro ? "☀  Tema claro" : "☾  Tema oscuro";
                botonTema.ForeColor = Color.White;
                botonTema.ToolTipText = accion;
                botonTema.AccessibleName = accion;
            }

            menu.PerformLayout();
            menu.Invalidate();
        }

        private void EstilizarOpciones(ToolStripItemCollection opciones)
        {
            foreach (ToolStripItem opcion in opciones)
            {
                opcion.ForeColor = TextoPrincipal;

                if (opcion is ToolStripDropDownItem desplegable)
                {
                    EstilizarOpciones(desplegable.DropDownItems);
                }
            }
        }

        private void PrepararEncabezadoPrincipal(Form ventana)
        {
            var distribucion = ventana.Controls.OfType<TableLayoutPanel>().FirstOrDefault();

            if (distribucion is null || distribucion.RowStyles.Count < 2)
            {
                return;
            }

            var encabezado = distribucion.Controls.OfType<Panel>()
                .FirstOrDefault(EsEncabezado);

            var titulo = encabezado?.Controls.OfType<Label>()
                .FirstOrDefault(etiqueta => etiqueta.Text == "Desarrollo Social");

            if (encabezado is null || titulo is null)
            {
                return;
            }

            distribucion.RowStyles[0].Height = 96;
            distribucion.RowStyles[1].Height = 100;
            int izquierda = 24;

            if (logo is not null)
            {
                var placa = new Panel
                {
                    Location = new Point(24, 15),
                    Size = new Size(84, 64),
                    BackColor = Color.White
                };

                placa.Controls.Add(new PictureBox
                {
                    Location = new Point(7, 6),
                    Size = new Size(70, 52),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = logo,
                    AccessibleName = "Logo de la Municipalidad de Guaminí"
                });

                encabezado.Controls.Add(placa);
                izquierda = 126;
            }

            titulo.Location = new Point(izquierda, 19);

            encabezado.Controls.Add(new Label
            {
                Text = "Municipalidad de Guaminí",
                Location = new Point(izquierda + 2, 54),
                AutoSize = true
            });

            var barra = distribucion.Controls.OfType<FlowLayoutPanel>().FirstOrDefault();

            if (barra is not null)
            {
                barra.Padding = new Padding(20, 20, 20, 0);
            }
        }

        private static bool EsEncabezado(Panel panel)
        {
            return panel.Name == "EncabezadoConTema" ||
                   panel.BackColor == AzulOscuro ||
                   panel.BackColor == Color.FromArgb(26, 53, 86);
        }

        private void EstilizarEncabezado(Panel encabezado)
        {
            encabezado.Name = "EncabezadoConTema";
            encabezado.BackColor = Superficie;

            foreach (Label etiqueta in encabezado.Controls.OfType<Label>())
            {
                bool subtitulo = etiqueta.Text == "Municipalidad de Guaminí" ||
                    etiqueta.Text.StartsWith("DNI:", StringComparison.Ordinal);

                etiqueta.ForeColor = subtitulo ? TextoSuave : TextoPrincipal;
            }

            foreach (Panel placa in encabezado.Controls.OfType<Panel>())
            {
                if (placa.Region is null &&
                    placa.ClientSize.Width > 0 &&
                    placa.ClientSize.Height > 0 &&
                    placa.Controls.OfType<PictureBox>().Any())
                {
                    using var forma = RectanguloRedondeado(placa.ClientRectangle, 12);
                    placa.Region = new Region(forma);
                }
            }

            if (encabezado.Controls["SeparadorEncabezado"] is not Panel separador)
            {
                separador = new Panel
                {
                    Name = "SeparadorEncabezado",
                    Dock = DockStyle.Bottom,
                    Height = 1
                };

                encabezado.Controls.Add(separador);
            }

            separador.BackColor = Borde;
        }

        private void EstilizarGrilla(DataGridView grilla)
        {
            grilla.BackgroundColor = Superficie;
            grilla.BorderStyle = BorderStyle.None;
            grilla.GridColor = Borde;
            grilla.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grilla.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grilla.EnableHeadersVisualStyles = false;
            grilla.ColumnHeadersHeight = 38;
            grilla.RowTemplate.Height = 38;

            var cabecera = grilla.ColumnHeadersDefaultCellStyle;
            cabecera.BackColor = CabeceraTabla;
            cabecera.ForeColor = TextoPrincipal;
            cabecera.SelectionBackColor = CabeceraTabla;
            cabecera.SelectionForeColor = TextoPrincipal;
            cabecera.Padding = new Padding(7, 0, 4, 0);

            var celdas = grilla.DefaultCellStyle;
            celdas.BackColor = Superficie;
            celdas.ForeColor = TextoPrincipal;
            celdas.SelectionBackColor = Seleccion;
            celdas.SelectionForeColor = TextoPrincipal;
            celdas.Padding = new Padding(7, 0, 4, 0);

            grilla.AlternatingRowsDefaultCellStyle.BackColor = oscuro
                ? Color.FromArgb(26, 39, 54)
                : Color.FromArgb(248, 251, 253);

            foreach (DataGridViewRow fila in grilla.Rows)
            {
                fila.Height = 38;
            }

            grilla.Invalidate();
        }

        private void DibujarAccion(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (sender is not DataGridView grilla || e.RowIndex < 0 ||
                e.ColumnIndex < 0 ||
                grilla.Columns[e.ColumnIndex] is not DataGridViewButtonColumn ||
                e.Graphics is not Graphics dibujo)
            {
                return;
            }

            Rectangle rectangulo = Rectangle.Inflate(e.CellBounds, -7, -5);

            if (rectangulo.Width < 16 || rectangulo.Height < 16)
            {
                return;
            }

            e.PaintBackground(e.CellBounds, true);

            string texto = Convert.ToString(e.FormattedValue) ?? string.Empty;
            bool editar = texto == "Editar";
            var estado = dibujo.Save();

            try
            {
                dibujo.SmoothingMode = SmoothingMode.AntiAlias;

                using var forma = RectanguloRedondeado(rectangulo, 8);
                using var relleno = new SolidBrush(editar ? Superficie : Seleccion);
                using var contorno = new Pen(Borde);

                dibujo.FillPath(relleno, forma);

                if (editar || (grilla.Focused &&
                    grilla.CurrentCellAddress == new Point(e.ColumnIndex, e.RowIndex)))
                {
                    dibujo.DrawPath(contorno, forma);
                }
            }
            finally
            {
                dibujo.Restore(estado);
            }

            TextRenderer.DrawText(
                dibujo, texto, grilla.Font, rectangulo,
                editar || oscuro ? TextoPrincipal : Azul,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis);

            e.Handled = true;
        }

        private void EstilizarBoton(Button boton)
        {
            boton.FlatStyle = FlatStyle.Flat;
            boton.UseVisualStyleBackColor = false;
            boton.Cursor = Cursors.Hand;

            var (fondo, texto) = boton.Text switch
            {
                "Empleado" => (Color.FromArgb(255, 232, 200), AzulOscuro),
                "Aprobar" => (Color.FromArgb(0, 112, 91), Color.White),
                "Rechazar" or "Confirmar rechazo" or "Eliminar pendiente"
                    => (Color.FromArgb(151, 51, 65), Color.White),
                "Administrador" or "Entrar" or "Guardar" or "Consultar"
                    or "Nuevo beneficiario" or "Crear beneficiario" or "Nueva solicitud" or "Agregar solicitud" or "Aplicar cambios" or "Registrar solicitud" or "Registrar entrega"
                    => (Azul, Color.White),
                _ => (Superficie, TextoPrincipal)
            };

            boton.BackColor = fondo;
            boton.ForeColor = texto;
            boton.FlatAppearance.BorderColor = fondo == Superficie ? Borde : fondo;
        }

        private static IEnumerable<DataGridView> BuscarGrillas(Control contenedor)
        {
            foreach (Control hijo in contenedor.Controls)
            {
                if (hijo is DataGridView grilla)
                {
                    yield return grilla;
                }

                foreach (DataGridView descendiente in BuscarGrillas(hijo))
                {
                    yield return descendiente;
                }
            }
        }

        private static GraphicsPath RectanguloRedondeado(Rectangle r, int radio)
        {
            int diametro = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
            var forma = new GraphicsPath();

            forma.AddArc(r.Left, r.Top, diametro, diametro, 180, 90);
            forma.AddArc(r.Right - diametro, r.Top, diametro, diametro, 270, 90);
            forma.AddArc(r.Right - diametro, r.Bottom - diametro,
                diametro, diametro, 0, 90);
            forma.AddArc(r.Left, r.Bottom - diametro,
                diametro, diametro, 90, 90);
            forma.CloseFigure();

            return forma;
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

        private static bool LeerPreferencia()
        {
            try
            {
                using var clave = Registry.CurrentUser.OpenSubKey(RutaPreferencias);
                return clave?.GetValue(NombrePreferencia) is int valor && valor == 1;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException
                or System.Security.SecurityException or IOException)
            {
                return false;
            }
        }

        private void GuardarPreferencia()
        {
            try
            {
                using var clave = Registry.CurrentUser.CreateSubKey(RutaPreferencias);
                clave?.SetValue(NombrePreferencia, oscuro ? 1 : 0, RegistryValueKind.DWord);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException
                or System.Security.SecurityException or IOException)
            {
            }
        }

        private void QuitarVentana(object? sender, EventArgs e)
        {
            if (sender is Form ventana)
            {
                ventanas.Remove(ventana);
            }
        }

        public void Dispose()
        {
            Application.Idle -= PrepararVentanas;

            foreach (Form ventana in ventanas)
            {
                ventana.Disposed -= QuitarVentana;
            }

            ventanas.Clear();
            logo?.Dispose();
        }

        private sealed class EstiloMenu : ToolStripProfessionalRenderer
        {
            public EstiloMenu(Color fondo, Color seleccion, Color borde)
                : base(new ColoresMenu(fondo, seleccion, borde))
            {
            }

            protected override void OnRenderMenuItemBackground(
                ToolStripItemRenderEventArgs e)
            {
                if (e.Item.Name is not (NombreBotonTema or "AccionPrincipal"))
                {
                    base.OnRenderMenuItemBackground(e);
                    return;
                }

                var rectangulo = new Rectangle(
                    0, 0, e.Item.Width - 1, e.Item.Height - 1);

                if (rectangulo.Width <= 0 || rectangulo.Height <= 0)
                {
                    return;
                }

                var estado = e.Graphics.Save();

                try
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                    using var forma = RectanguloRedondeado(rectangulo, 8);
                    using var relleno = new SolidBrush(
                        e.Item.Selected ? Color.FromArgb(0, 75, 122) : Azul);

                    e.Graphics.FillPath(relleno, forma);
                }
                finally
                {
                    e.Graphics.Restore(estado);
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (e.Item.Name is NombreBotonTema or "AccionPrincipal")
                {
                    e.TextColor = Color.White;
                }

                base.OnRenderItemText(e);
            }
        }

        private sealed class ColoresMenu : ProfessionalColorTable
        {
            private readonly Color fondo;
            private readonly Color seleccion;
            private readonly Color borde;

            public ColoresMenu(Color fondo, Color seleccion, Color borde)
            {
                this.fondo = fondo;
                this.seleccion = seleccion;
                this.borde = borde;
            }

            public override Color MenuStripGradientBegin => fondo;
            public override Color MenuStripGradientEnd => fondo;
            public override Color ToolStripDropDownBackground => fondo;
            public override Color ImageMarginGradientBegin => fondo;
            public override Color ImageMarginGradientMiddle => fondo;
            public override Color ImageMarginGradientEnd => fondo;
            public override Color MenuItemSelected => seleccion;
            public override Color MenuItemSelectedGradientBegin => seleccion;
            public override Color MenuItemSelectedGradientEnd => seleccion;
            public override Color MenuItemPressedGradientBegin => seleccion;
            public override Color MenuItemPressedGradientMiddle => seleccion;
            public override Color MenuItemPressedGradientEnd => seleccion;
            public override Color MenuItemBorder => borde;
            public override Color MenuBorder => borde;
        }
    }
}
