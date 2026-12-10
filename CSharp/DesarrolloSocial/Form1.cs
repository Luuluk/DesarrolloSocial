using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DesarrolloSocial.Controladores;
using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;
using DesarrolloSocial.Vistas;
using MySqlConnector;

namespace DesarrolloSocial
{
    public partial class FrmPrincipal : Form
    {
        private static readonly Color AzulOscuro = Color.FromArgb(26, 53, 86);
        private static readonly Color AzulBoton = Color.FromArgb(29, 91, 155);
        private static readonly Color Fondo = Color.FromArgb(244, 247, 251);

        private readonly BeneficiarioRepositorio repositorio = new();
        private readonly List<Beneficiario> beneficiarios = new();

        public FrmPrincipal() : this("Empleado")
        {
        }

        internal FrmPrincipal(string rol)
        {
            InitializeComponent();

            bool puedeEditarDni = string.Equals(
                rol, "Administrador", StringComparison.Ordinal);

            Text = "Desarrollo Social";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1000, 600);
            MinimumSize = new Size(900, 500);
            BackColor = Fondo;

            var pantalla = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };

            pantalla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pantalla.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            pantalla.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            pantalla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var encabezado = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                BackColor = AzulOscuro
            };

            encabezado.Controls.Add(new Label
            {
                AutoSize = true,
                Location = new Point(20, 20),
                Font = new Font("Segoe UI", 17, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "Desarrollo Social"
            });

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = new Padding(20, 10, 20, 0),
                WrapContents = false
            };

            var campoBusqueda = new Panel { Width = 320, Height = 60 };
            var txtBuscar = new TextBox
            {
                Location = new Point(0, 24),
                Width = 315
            };

            campoBusqueda.Controls.AddRange(new Control[]
            {
                new Label
                {
                    AutoSize = true,
                    Text = "Buscar por nombre, apellido, DNI o localidad"
                },
                txtBuscar
            });

            var btnNuevo = CrearBoton("Crear beneficiario", 160);
            btnNuevo.Margin = new Padding(8, 18, 10, 0);
            btnNuevo.Enabled = false;

            var btnSolicitud = CrearBoton("Nueva solicitud", 122);
            btnSolicitud.Margin = new Padding(8, 18, 0, 0);
            btnSolicitud.Enabled = false;

            barra.Controls.AddRange(new Control[]
            {
                campoBusqueda, btnNuevo, btnSolicitud
            });

            if (puedeEditarDni)
            {
                var menuBackup = new MenuStrip
                {
                    Dock = DockStyle.None,
                    Stretch = false,
                    Margin = new Padding(8, 18, 0, 0)
                };

                BackupControlador.AgregarAlMenu(
                    this, menuBackup, puedeEditarDni, repositorio.CrearBackupAsync);

                barra.Controls.Add(menuBackup);
            }

            var contenido = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = new Padding(20, 0, 20, 20),
                ColumnCount = 2,
                RowCount = 1
            };

            contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var columnaPanel = new ColumnStyle(SizeType.Absolute, 0);
            contenido.ColumnStyles.Add(columnaPanel);
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var grilla = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 36
            };

            grilla.RowTemplate.Height = 34;
            grilla.GridColor = Color.FromArgb(222, 230, 240);
            grilla.ColumnHeadersDefaultCellStyle.BackColor = AzulBoton;
            grilla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grilla.ColumnHeadersDefaultCellStyle.SelectionBackColor = AzulBoton;
            grilla.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            grilla.DefaultCellStyle.SelectionBackColor = Color.FromArgb(211, 229, 248);
            grilla.DefaultCellStyle.SelectionForeColor = AzulOscuro;
            grilla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 242, 250);

            var columnaFicha = CrearColumnaBoton("Ver ficha", 90);
            var columnaEditar = CrearColumnaBoton("Editar", 72);

            grilla.Columns.AddRange(
                CrearColumna("Apellido ▾", nameof(Beneficiario.Apellido)),
                CrearColumna("Nombre ▾", nameof(Beneficiario.Nombre)),
                CrearColumna("DNI", nameof(Beneficiario.Dni)),
                CrearColumna("Localidad ▾", nameof(Beneficiario.Localidad)),
                columnaFicha,
                columnaEditar);

            var panel = new GroupBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(16, 0, 0, 0),
                Height = 410,
                Width = 235,
                BackColor = Color.White,
                Visible = false
            };

            var campos = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            panel.Controls.Add(campos);

            var lblDni = AgregarEtiqueta(campos, "DNI", 24);
            var txtDni = CrearCampo(campos, 24, 20);
            var txtNombre = AgregarCampo(campos, "Nombre", 88, 100);
            var txtApellido = AgregarCampo(campos, "Apellido", 152, 100);

            AgregarEtiqueta(campos, "Localidad", 216);

            var cmbLocalidad = new ComboBox
            {
                Location = new Point(14, 235),
                Width = 220,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = nameof(Localidad.Nombre),
                ValueMember = nameof(Localidad.Id)
            };

            var txtDomicilio = AgregarCampo(campos, "Domicilio", 280, 150);
            var txtTelefono = AgregarCampo(campos, "Teléfono", 344, 30);
            var txtCorreo = AgregarCampo(campos, "Correo electrónico", 408, 254);
            txtDni.PlaceholderText = "Hasta 8 dígitos";
            txtTelefono.PlaceholderText = "10 dígitos con código de área";

            var avisos = new AvisosCamposBeneficiario();
            foreach (var (nombre, campo) in new (string, Control)[]
            {
                (nameof(Beneficiario.Dni), txtDni),
                (nameof(Beneficiario.Nombre), txtNombre),
                (nameof(Beneficiario.Apellido), txtApellido),
                (nameof(Beneficiario.Localidad), cmbLocalidad),
                (nameof(Beneficiario.Domicilio), txtDomicilio),
                (nameof(Beneficiario.Telefono), txtTelefono),
                (nameof(Beneficiario.CorreoElectronico), txtCorreo)
            })
            {
                var aviso = avisos.Asociar(nombre, campo);
                aviso.SetBounds(campo.Left, campo.Bottom + 1, 248, 17);
                campos.Controls.Add(aviso);
            }

            byte[]? fotoEnEdicion = null;
            var btnFoto = CrearBoton("Adjuntar foto carnet", 175);
            btnFoto.Location = new Point(14, 474);
            btnFoto.Click += (sender, e) =>
            {
                if (FrmCrearBeneficiario.ElegirFoto(this) is byte[] foto)
                {
                    fotoEnEdicion = foto;
                    btnFoto.Text = "Foto adjunta · cambiar";
                }
            };

            var btnEliminarPersona = CrearBoton("Eliminar registro", 175);
            btnEliminarPersona.Location = new Point(14, 562);

            var btnGuardar = CrearBoton("Aplicar cambios", 110);
            btnGuardar.Location = new Point(14, 518);

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                Location = new Point(134, 518),
                Size = new Size(95, 34)
            };

            campos.Controls.AddRange(new Control[] { cmbLocalidad, btnFoto, btnGuardar, btnCancelar, btnEliminarPersona });
            NavegacionTeclado.Ordenar(txtDni, txtNombre, txtApellido, cmbLocalidad,
                txtDomicilio, txtTelefono, txtCorreo, btnFoto, btnGuardar, btnCancelar, btnEliminarPersona);

            Beneficiario? personaEnEdicion = null;

            var filtros = new Dictionary<int, string>();
            int columnaOrden = 0;
            bool ordenDescendente = false;

            static string ValorColumna(Beneficiario persona, int columna)
            {
                return columna switch
                {
                    1 => persona.Nombre,
                    3 => persona.Localidad,
                    _ => persona.Apellido
                };
            }

            void ActualizarLista()
            {
                string filtro = txtBuscar.Text.Trim();
                const StringComparison comparacion = StringComparison.CurrentCultureIgnoreCase;
                IEnumerable<Beneficiario> visibles = beneficiarios.Where(persona =>
                    ($"{persona.Nombre} {persona.Apellido}".Contains(filtro, comparacion)
                     || $"{persona.Apellido} {persona.Nombre}".Contains(filtro, comparacion)
                     || persona.Dni.Contains(filtro)
                     || persona.Localidad.Contains(filtro, comparacion))
                    && filtros.All(regla => string.Equals(
                        ValorColumna(persona, regla.Key), regla.Value, comparacion)));

                var ordenados = ordenDescendente
                    ? visibles.OrderByDescending(persona => ValorColumna(persona, columnaOrden))
                    : visibles.OrderBy(persona => ValorColumna(persona, columnaOrden));

                grilla.DataSource = ordenados
                    .ThenBy(persona => persona.Apellido)
                    .ThenBy(persona => persona.Nombre)
                    .ThenBy(persona => persona.Id)
                    .ToList();
            }

            var menuFiltro = new ContextMenuStrip();
            Disposed += (sender, e) => menuFiltro.Dispose();

            grilla.ColumnHeaderMouseClick += (sender, e) =>
            {
                int columna = e.ColumnIndex;
                if (columna is not (0 or 1 or 3))
                {
                    return;
                }

                while (menuFiltro.Items.Count > 0)
                {
                    var opcion = menuFiltro.Items[0];
                    menuFiltro.Items.RemoveAt(0);
                    opcion.Dispose();
                }
                menuFiltro.Items.Add("Ordenar A–Z", null, (s, args) =>
                {
                    columnaOrden = columna;
                    ordenDescendente = false;
                    ActualizarLista();
                });
                menuFiltro.Items.Add("Ordenar Z–A", null, (s, args) =>
                {
                    columnaOrden = columna;
                    ordenDescendente = true;
                    ActualizarLista();
                });
                if (columna == 3) menuFiltro.Items.Add(new ToolStripSeparator());
                var limpiar = menuFiltro.Items.Add("Quitar filtro", null, (s, args) =>
                {
                    filtros.Remove(columna);
                    ActualizarLista();
                });
                limpiar.Enabled = filtros.ContainsKey(columna);
                limpiar.Visible = columna == 3;

                foreach (string valor in beneficiarios.Where(_ => columna == 3).Select(p => ValorColumna(p, columna))
                    .Distinct(StringComparer.CurrentCultureIgnoreCase)
                    .OrderBy(valor => valor, StringComparer.CurrentCultureIgnoreCase))
                {
                    var item = new ToolStripMenuItem(valor)
                    {
                        Checked = filtros.TryGetValue(columna, out string? actual) &&
                            string.Equals(actual, valor, StringComparison.CurrentCultureIgnoreCase)
                    };
                    item.Click += (s, args) =>
                    {
                        filtros[columna] = valor;
                        ActualizarLista();
                    };
                    menuFiltro.Items.Add(item);
                }

                menuFiltro.BackColor = grilla.BackgroundColor;
                menuFiltro.ForeColor = grilla.DefaultCellStyle.ForeColor;
                foreach (ToolStripItem item in menuFiltro.Items)
                {
                    item.ForeColor = menuFiltro.ForeColor;
                }

                Rectangle cabecera = grilla.GetCellDisplayRectangle(columna, -1, true);
                menuFiltro.Show(grilla, new Point(cabecera.Left, cabecera.Bottom));
            };

            grilla.CurrentCellChanged += (sender, e) =>
                btnSolicitud.Enabled = beneficiarios.Count > 0 || btnNuevo.Enabled;

            btnSolicitud.Click += async (sender, e) =>
            {
                using var ventana = new FrmNuevaSolicitud();
                if (ventana.ShowDialog(this) == DialogResult.OK || ventana.CreoBeneficiario)
                {
                    try
                    {
                        var registros = await repositorio.ListarAsync();
                        if (IsDisposed) return;
                        beneficiarios.Clear();
                        beneficiarios.AddRange(registros);
                        ActualizarLista();
                    }
                    catch (Exception ex)
                    {
                        if (!IsDisposed)
                            AvisoVisual.Mostrar(this, "Actualizar beneficiarios", ex.Message);
                    }
                }
            };

            void AbrirPanel(Beneficiario? persona)
            {
                avisos.Limpiar();
                personaEnEdicion = persona;
                fotoEnEdicion = persona?.Foto;
                btnFoto.Text = fotoEnEdicion is null ? "Adjuntar foto carnet" : "Cambiar foto carnet";
                btnEliminarPersona.Visible = puedeEditarDni && persona is not null;
                bool dniBloqueado = persona is not null && !puedeEditarDni;

                panel.Text = persona is null ? "Nuevo beneficiario" : "Editar beneficiario";
                lblDni.Text = dniBloqueado ? "DNI (bloqueado)" : "DNI";
                txtDni.Enabled = !dniBloqueado;
                txtDni.Text = persona?.Dni ?? string.Empty;
                txtNombre.Text = persona?.Nombre ?? string.Empty;
                txtApellido.Text = persona?.Apellido ?? string.Empty;
                txtDomicilio.Text = persona?.Domicilio ?? string.Empty;
                txtTelefono.Text = persona?.Telefono ?? string.Empty;
                txtCorreo.Text = persona?.CorreoElectronico ?? string.Empty;

                cmbLocalidad.SelectedIndex = -1;

                if (persona?.LocalidadId is int localidadId)
                {
                    cmbLocalidad.SelectedValue = localidadId;
                }

                columnaPanel.Width = 292;
                panel.Visible = true;
                btnNuevo.Enabled = false;

                if (dniBloqueado)
                {
                    txtNombre.Focus();
                }
                else
                {
                    txtDni.Focus();
                }
            }

            void CerrarPanel()
            {
                personaEnEdicion = null;
                panel.Visible = false;
                columnaPanel.Width = 0;
                btnNuevo.Enabled = cmbLocalidad.Items.Count > 0;
                txtBuscar.Focus();
            }

            txtBuscar.TextChanged += (sender, e) => ActualizarLista();
            btnNuevo.Click += (sender, e) =>
            {
                using var ventana = new FrmCrearBeneficiario();
                if (ventana.ShowDialog(this) == DialogResult.OK && ventana.BeneficiarioCreado is { } persona)
                {
                    beneficiarios.Add(persona);
                    ActualizarLista();
                }
            };
            btnCancelar.Click += (sender, e) => CerrarPanel();

            grilla.CellContentClick += (sender, e) =>
            {
                if (e.RowIndex < 0 ||
                    grilla.Rows[e.RowIndex].DataBoundItem is not Beneficiario persona)
                {
                    return;
                }

                if (e.ColumnIndex == columnaFicha.Index)
                {
                    using var ficha = new FrmFichaBeneficiario(persona, puedeEditarDni);
                    if (ficha.ShowDialog(this) == DialogResult.OK)
                    {
                        beneficiarios.Remove(persona);
                        ActualizarLista();
                    }
                }
                else if (e.ColumnIndex == columnaEditar.Index &&
                         !panel.Visible && cmbLocalidad.Items.Count > 0)
                {
                    AbrirPanel(persona);
                }
            };

            Shown += async (sender, e) =>
            {
                try
                {
                    var personas = await repositorio.ListarAsync();

                    if (IsDisposed)
                    {
                        return;
                    }

                    beneficiarios.AddRange(personas);
                    ActualizarLista();

                    var localidades = await repositorio.ListarLocalidadesAsync();

                    if (!IsDisposed)
                    {
                        cmbLocalidad.DataSource = localidades;
                        btnNuevo.Enabled = localidades.Count > 0;
                        btnSolicitud.Enabled = true;
                    }
                }
                catch (Exception ex)
                {
                    if (!IsDisposed)
                    {
                        MessageBox.Show(this, ex.Message, "No se pudieron cargar los datos");
                    }
                }
            };

            btnEliminarPersona.Click += async (sender, e) =>
            {
                if (!puedeEditarDni || personaEnEdicion is not Beneficiario persona ||
                    !AvisoVisual.Mostrar(this, "Eliminar registro",
                        $"¿Eliminar a {persona.Nombre} {persona.Apellido}? Solo se permite si no tiene historial.", true))
                    return;
                panel.Enabled = false;
                grilla.Enabled = false;
                try
                {
                    if (await repositorio.EliminarBeneficiarioSinHistorialAsync(persona.Id))
                    {
                        beneficiarios.Remove(persona);
                        ActualizarLista();
                        CerrarPanel();
                    }
                    else AvisoVisual.Mostrar(this, "Registro conservado", "Esta persona no se puede borrar porque tiene historial o ya no está disponible.");
                }
                catch (Exception ex)
                {
                    if (!IsDisposed) AvisoVisual.Mostrar(this, "No se pudo eliminar", ex.Message);
                }
                finally
                {
                    if (!IsDisposed) panel.Enabled = grilla.Enabled = true;
                }
            };

            btnGuardar.Click += async (sender, e) =>
            {
                var original = personaEnEdicion;
                bool sePuedeCambiarDni = original is null || puedeEditarDni;
                string dni = sePuedeCambiarDni
                    ? txtDni.Text.Trim()
                    : original!.Dni;

                var localidad = cmbLocalidad.SelectedItem as Localidad;
                var persona = new Beneficiario
                {
                    Id = original?.Id ?? 0,
                    Dni = dni,
                    Nombre = txtNombre.Text,
                    Apellido = txtApellido.Text.Trim(),
                    LocalidadId = localidad?.Id,
                    Localidad = localidad?.Nombre ?? "Sin asignar",
                    Domicilio = txtDomicilio.Text.Trim(),
                    Telefono = txtTelefono.Text.Trim(),
                    CorreoElectronico = txtCorreo.Text.Trim(),
                    Foto = fotoEnEdicion
                };
                if (avisos.Mostrar(ValidacionBeneficiario.Revisar(persona, sePuedeCambiarDni)))
                    return;

                panel.Enabled = false;
                grilla.Enabled = false;

                try
                {
                    if (original is null)
                    {
                        await repositorio.GuardarAsync(persona);
                        beneficiarios.Add(persona);
                    }
                    else
                    {
                        await repositorio.ActualizarAsync(persona, puedeEditarDni);
                        original.Dni = persona.Dni;
                        original.Nombre = persona.Nombre;
                        original.Apellido = persona.Apellido;
                        original.LocalidadId = persona.LocalidadId;
                        original.Localidad = persona.Localidad;
                        original.Domicilio = persona.Domicilio;
                        original.Telefono = persona.Telefono;
                        original.CorreoElectronico = persona.CorreoElectronico;
                        original.Foto = persona.Foto;
                    }

                    if (!IsDisposed)
                    {
                        if (txtBuscar.TextLength > 0)
                        {
                            txtBuscar.Clear();
                        }
                        else
                        {
                            ActualizarLista();
                        }

                        CerrarPanel();
                    }
                }
                catch (MySqlException ex) when (ex.Number == 1062)
                {
                    if (!IsDisposed)
                    {
                        MessageBox.Show(this, "Ya existe un beneficiario con ese DNI.");
                    }
                }
                catch (Exception ex)
                {
                    if (!IsDisposed)
                    {
                        MessageBox.Show(this, ex.Message, "No se pudo guardar");
                    }
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        panel.Enabled = true;
                        grilla.Enabled = true;
                    }
                }
            };

            contenido.Controls.Add(grilla, 0, 0);
            contenido.Controls.Add(panel, 1, 0);
            grilla.StandardTab = true;
            NavegacionTeclado.Ordenar(grilla, panel);
            pantalla.Controls.Add(encabezado, 0, 0);
            pantalla.Controls.Add(barra, 0, 1);
            pantalla.Controls.Add(contenido, 0, 2);
            Controls.Add(pantalla);
        }

        private static DataGridViewTextBoxColumn CrearColumna(string titulo, string propiedad)
        {
            return new DataGridViewTextBoxColumn
            {
                HeaderText = titulo,
                DataPropertyName = propiedad
            };
        }

        private static DataGridViewButtonColumn CrearColumnaBoton(string texto, int ancho)
        {
            return new DataGridViewButtonColumn
            {
                HeaderText = texto,
                Text = texto,
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = ancho
            };
        }

        private static Button CrearBoton(string texto, int ancho)
        {
            var boton = new Button
            {
                Text = texto,
                Size = new Size(ancho, 34),
                BackColor = AzulBoton,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false
            };

            boton.FlatAppearance.BorderSize = 0;
            return boton;
        }

        private static Label AgregarEtiqueta(Control grupo, string texto, int arriba)
        {
            var etiqueta = new Label
            {
                AutoSize = true,
                Location = new Point(14, arriba),
                Text = texto
            };

            grupo.Controls.Add(etiqueta);
            return etiqueta;
        }

        private static TextBox AgregarCampo(
            Control grupo, string etiqueta, int arriba, int maximo)
        {
            AgregarEtiqueta(grupo, etiqueta, arriba);
            return CrearCampo(grupo, arriba, maximo);
        }

        private static TextBox CrearCampo(Control grupo, int arriba, int maximo)
        {
            var campo = new TextBox
            {
                Location = new Point(14, arriba + 19),
                Width = 220,
                MaxLength = maximo
            };

            grupo.Controls.Add(campo);
            return campo;
        }
    }
}
