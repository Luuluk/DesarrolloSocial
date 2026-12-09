using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas
{
    internal class FrmSolicitudes : Form
    {
        private sealed record FilaSolicitud(
            int Id,
            DateTime Fecha,
            string Apellido,
            string Nombre,
            string Dni,
            string Localidad,
            string TipoAyuda,
            int TipoAyudaId,
            string Descripcion,
            string Estado,
            Beneficiario Beneficiario);

        private readonly BeneficiarioRepositorio repositorio = new();

        private readonly ComboBox cmbEstado = new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 120
        };

        private readonly ComboBox cmbLocalidad = new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(Localidad.Nombre),
            Width = 130
        };

        private readonly ComboBox cmbTipo = new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TipoAyuda.Nombre),
            Width = 140
        };

        private readonly DateTimePicker desde = new()
        {
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Checked = false,
            Width = 125
        };

        private readonly DateTimePicker hasta = new()
        {
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Checked = false,
            Width = 125
        };

        private readonly Button btnConsultar = new()
        {
            Text = "Consultar",
            AutoSize = true
        };

        private readonly Button btnFicha = new()
        {
            Text = "Ver solicitud",
            AutoSize = true,
            Enabled = false
        };

        private readonly Button btnEditar = new()
        {
            Text = "Editar solicitud",
            AutoSize = true,
            Enabled = false
        };

        private readonly TextBox buscarPersona = new() { Width = 180, PlaceholderText = "Apellido, nombre o DNI" };
        private List<FilaSolicitud> filasCargadas = new();
        private int ordenColumna = -1;
        private bool ordenDescendente;

        private readonly Label lblResultado = new() { AutoSize = true };

        private readonly DataGridView grilla = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false
        };

        private bool cargando;
        private bool filtrosCargados;

        private readonly bool esAdministrador;

        public FrmSolicitudes(bool esAdministrador = false)
        {
            this.esAdministrador = esAdministrador;
            Text = "Listado general de solicitudes";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1040, 480);
            MinimumSize = new Size(840, 400);

            cmbEstado.Items.AddRange(new[] { "Todos", "Pendiente", "Aprobada", "Rechazada" });
            cmbEstado.SelectedIndex = 0;

            var filtros = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            AgregarFiltro(filtros, "Buscar beneficiario", buscarPersona);
            AgregarFiltro(filtros, "Estado", cmbEstado);
            AgregarFiltro(filtros, "Localidad de residencia", cmbLocalidad);
            AgregarFiltro(filtros, "Tipo de ayuda", cmbTipo);
            AgregarFiltro(filtros, "Desde (opcional)", desde);
            AgregarFiltro(filtros, "Hasta (opcional)", hasta);

            var acciones = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true
            };

            lblResultado.Margin = new Padding(12, 8, 0, 0);
            acciones.Controls.AddRange(new Control[]
            {
                btnConsultar, btnFicha, btnEditar, lblResultado
            });

            grilla.Columns.AddRange(
                Columna("N.º", nameof(FilaSolicitud.Id), 40),
                Columna("Fecha", nameof(FilaSolicitud.Fecha), 110, "dd/MM/yyyy HH:mm"),
                Columna("Apellido", nameof(FilaSolicitud.Apellido), 90),
                Columna("Nombre", nameof(FilaSolicitud.Nombre), 90),
                Columna("DNI", nameof(FilaSolicitud.Dni), 75),
                Columna("Localidad", nameof(FilaSolicitud.Localidad), 90),
                Columna("Tipo de ayuda", nameof(FilaSolicitud.TipoAyuda), 100),
                Columna("Descripción", nameof(FilaSolicitud.Descripcion), 160),
                Columna("Estado", nameof(FilaSolicitud.Estado), 85));

            var contenido = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 3
            };

            contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            contenido.Controls.Add(filtros, 0, 0);
            contenido.Controls.Add(acciones, 0, 1);
            contenido.Controls.Add(grilla, 0, 2);
            Controls.Add(contenido);

            Shown += async (sender, e) => await CargarAsync();
            btnConsultar.Click += async (sender, e) => await CargarAsync();
            buscarPersona.TextChanged += (sender, e) => AplicarBusqueda();
            grilla.ColumnHeaderMouseClick += (sender, e) =>
            {
                if (e.ColumnIndex < 0) return;
                ordenDescendente = ordenColumna == e.ColumnIndex && !ordenDescendente;
                ordenColumna = e.ColumnIndex;
                AplicarBusqueda();
            };
            grilla.SelectionChanged += (sender, e) => ActualizarBotonFicha();
            btnEditar.Click += async (sender, e) => await EditarAsync();
            btnFicha.Click += async (sender, e) => await AbrirFichaAsync();
        }

        private async Task CargarAsync()
        {
            if (cargando || IsDisposed)
            {
                return;
            }

            DateTime? inicio = desde.Checked ? desde.Value.Date : null;
            DateTime? fin = hasta.Checked ? hasta.Value.Date : null;

            if (inicio.HasValue && fin.HasValue && inicio.Value > fin.Value)
            {
                MessageBox.Show(this, "La fecha Desde debe ser anterior o igual a Hasta.");
                return;
            }

            cargando = true;
            btnConsultar.Enabled = false;
            btnFicha.Enabled = false;
            btnEditar.Enabled = false;
            cmbEstado.Enabled = false;
            cmbLocalidad.Enabled = false;
            cmbTipo.Enabled = false;
            desde.Enabled = false;
            hasta.Enabled = false;
            buscarPersona.Enabled = false;
            filasCargadas.Clear();
            grilla.DataSource = null;
            lblResultado.Text = "Cargando solicitudes…";

            try
            {
                if (!filtrosCargados)
                {
                    var localidades = await repositorio.ListarLocalidadesAsync();
                    var tipos = await repositorio.ListarTiposAyudaAsync();

                    if (IsDisposed)
                    {
                        return;
                    }

                    localidades.Insert(0, new Localidad(0, "Todas"));
                    tipos.Insert(0, new TipoAyuda(0, "Todos"));

                    cmbLocalidad.DataSource = localidades;
                    cmbTipo.DataSource = tipos;
                    filtrosCargados = true;
                }

                string? estado = cmbEstado.SelectedIndex == 0
                    ? null
                    : cmbEstado.SelectedItem as string;

                int localidadId = (cmbLocalidad.SelectedItem as Localidad)?.Id ?? 0;
                int tipoId = (cmbTipo.SelectedItem as TipoAyuda)?.Id ?? 0;

                var filas = await ConsultarAsync(
                    estado, localidadId, tipoId, inicio, fin?.AddDays(1));

                if (!IsDisposed)
                {
                    filasCargadas = filas;
                    AplicarBusqueda();
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    lblResultado.Text = "No se pudieron cargar las solicitudes.";
                    MessageBox.Show(this, ex.Message, "Error al consultar");
                }
            }
            finally
            {
                cargando = false;

                if (!IsDisposed)
                {
                    btnConsultar.Enabled = true;
                    buscarPersona.Enabled = true;
                    cmbEstado.Enabled = true;
                    cmbLocalidad.Enabled = true;
                    cmbTipo.Enabled = true;
                    desde.Enabled = true;
                    hasta.Enabled = true;
                    ActualizarBotonFicha();
                }
            }
        }

        private void AplicarBusqueda()
        {
            string texto = buscarPersona.Text.Trim();
            var filas = filasCargadas.Where(f =>
                $"{f.Apellido} {f.Nombre}".Contains(texto, StringComparison.CurrentCultureIgnoreCase) ||
                $"{f.Nombre} {f.Apellido}".Contains(texto, StringComparison.CurrentCultureIgnoreCase) ||
                f.Dni.Contains(texto) || f.Id.ToString().Contains(texto));
            if (ordenColumna >= 0)
            {
                object Valor(FilaSolicitud f) => ordenColumna switch
                {
                    0 => f.Id,
                    1 => f.Fecha,
                    2 => f.Apellido,
                    3 => f.Nombre,
                    4 => f.Dni,
                    5 => f.Localidad,
                    6 => f.TipoAyuda,
                    7 => f.Descripcion,
                    _ => f.Estado
                };
                filas = ordenDescendente ? filas.OrderByDescending(Valor) : filas.OrderBy(Valor);
            }

            var resultado = filas.ToList();
            grilla.DataSource = resultado;
            grilla.ClearSelection();
            for (int i = 0; i < grilla.Columns.Count; i++)
                grilla.Columns[i].HeaderCell.SortGlyphDirection = i == ordenColumna
                    ? (ordenDescendente ? SortOrder.Descending : SortOrder.Ascending) : SortOrder.None;
            lblResultado.Text = $"Solicitudes encontradas: {resultado.Count}";
        }

        private void ActualizarBotonFicha()
        {
            btnFicha.Enabled = !cargando && grilla.SelectedRows.Count == 1;
            btnEditar.Enabled = btnFicha.Enabled &&
                grilla.SelectedRows[0].DataBoundItem is FilaSolicitud { Estado: "Pendiente" };
        }

        private async Task AbrirFichaAsync()
        {
            if (cargando || grilla.SelectedRows.Count != 1 ||
                grilla.SelectedRows[0].DataBoundItem is not FilaSolicitud fila)
            {
                return;
            }

            using (var ficha = new FrmFichaBeneficiario(fila.Beneficiario, esAdministrador, fila.Id))
            {
                ficha.ShowDialog(this);
            }

            await CargarAsync();
        }

        private async Task EditarAsync()
        {
            if (cargando || grilla.SelectedRows.Count != 1 ||
                grilla.SelectedRows[0].DataBoundItem is not FilaSolicitud { Estado: "Pendiente" } fila)
            {
                return;
            }

            using var ventana = new Form
            {
                Text = $"Editar solicitud N.º {fila.Id}",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(440, 230),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var tipo = new ComboBox
            {
                Left = 16,
                Top = 36,
                Width = 240,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = nameof(TipoAyuda.Nombre),
                ValueMember = nameof(TipoAyuda.Id)
            };

            var descripcion = new TextBox
            {
                Left = 16,
                Top = 91,
                Width = 408,
                Height = 75,
                Multiline = true,
                MaxLength = 500,
                Text = fila.Descripcion
            };

            var guardar = new Button { Text = "Guardar", Left = 16, Top = 182, Width = 100 };
            var cancelar = new Button
            {
                Text = "Cancelar",
                Left = 126,
                Top = 182,
                Width = 100,
                DialogResult = DialogResult.Cancel
            };

            var tipos = new List<TipoAyuda>();
            foreach (TipoAyuda opcion in cmbTipo.Items)
            {
                if (opcion.Id > 0)
                {
                    tipos.Add(opcion);
                }
            }

            ventana.Controls.AddRange(new Control[]
            {
                new Label { Text = "Tipo de ayuda", Left = 16, Top = 16, AutoSize = true },
                tipo,
                new Label { Text = "Descripción", Left = 16, Top = 70, AutoSize = true },
                descripcion, guardar, cancelar
            });
            ventana.Load += (sender, e) =>
            {
                tipo.DataSource = tipos;
                tipo.SelectedValue = fila.TipoAyudaId;
            };
            ventana.AcceptButton = guardar;
            ventana.CancelButton = cancelar;

            guardar.Click += (sender, e) =>
            {
                if (tipo.SelectedItem is not TipoAyuda || string.IsNullOrWhiteSpace(descripcion.Text))
                {
                    MessageBox.Show(ventana, "Elegí un tipo de ayuda y completá la descripción.");
                    return;
                }

                ventana.DialogResult = DialogResult.OK;
            };

            if (ventana.ShowDialog(this) != DialogResult.OK ||
                tipo.SelectedItem is not TipoAyuda elegido)
            {
                return;
            }

            string texto = descripcion.Text.Trim();
            if (elegido.Id == fila.TipoAyudaId && texto == fila.Descripcion)
            {
                return;
            }

            cargando = true;
            btnConsultar.Enabled = false;
            ActualizarBotonFicha();

            try
            {
                bool guardado = await repositorio.EditarSolicitudPendienteAsync(
                    fila.Id, fila.TipoAyudaId, fila.Descripcion, elegido.Id, texto);

                if (!guardado && !IsDisposed)
                {
                    MessageBox.Show(this, "La solicitud cambió. Revisá el listado actualizado.");
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    MessageBox.Show(this, ex.Message, "No se pudo editar la solicitud");
                }

                return;
            }
            finally
            {
                cargando = false;
                if (!IsDisposed)
                {
                    btnConsultar.Enabled = true;
                    ActualizarBotonFicha();
                }
            }

            await CargarAsync();
        }

        private static async Task<List<FilaSolicitud>> ConsultarAsync(
            string? estado, int localidadId, int tipoId,
            DateTime? desde, DateTime? hastaExclusiva)
        {
            using var conexion = DesarrolloSocial.Datos.BeneficiarioRepositorio.CrearConexion();
            await conexion.OpenAsync();

            const string sql = @"
                SELECT s.id, s.fecha, b.id, b.apellido, b.nombre, b.dni,
                       b.localidad_id, COALESCE(l.nombre, 'Sin asignar'),
                       t.nombre, s.descripcion, s.estado, b.domicilio, b.telefono, b.correo_electronico, s.tipo_ayuda_id, b.foto
                FROM solicitudes AS s
                INNER JOIN beneficiarios AS b ON b.id = s.beneficiario_id
                INNER JOIN tipos_ayuda AS t ON t.id = s.tipo_ayuda_id
                LEFT JOIN localidades AS l ON l.id = b.localidad_id
                WHERE (@estado IS NULL OR s.estado = @estado)
                  AND (@localidadId = 0
                       OR b.localidad_id = @localidadId
                       OR (@localidadId = -1 AND b.localidad_id IS NULL))
                  AND (@tipoId = 0 OR s.tipo_ayuda_id = @tipoId)
                  AND (@desde IS NULL OR s.fecha >= @desde)
                  AND (@hastaExclusiva IS NULL OR s.fecha < @hastaExclusiva)
                ORDER BY s.fecha DESC, s.id DESC";

            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@estado", (object?)estado ?? DBNull.Value);
            comando.Parameters.AddWithValue("@localidadId", localidadId);
            comando.Parameters.AddWithValue("@tipoId", tipoId);
            comando.Parameters.AddWithValue("@desde", (object?)desde ?? DBNull.Value);
            comando.Parameters.AddWithValue(
                "@hastaExclusiva", (object?)hastaExclusiva ?? DBNull.Value);

            var filas = new List<FilaSolicitud>();
            using var lector = await comando.ExecuteReaderAsync();

            while (await lector.ReadAsync())
            {
                var beneficiario = new Beneficiario
                {
                    Id = lector.GetInt32(2),
                    Apellido = lector.GetString(3),
                    Nombre = lector.GetString(4),
                    Dni = lector.GetString(5),
                    LocalidadId = lector.IsDBNull(6) ? null : lector.GetInt32(6),
                    Localidad = lector.GetString(7),
                    Domicilio = lector.IsDBNull(11) ? string.Empty : lector.GetString(11),
                    Telefono = lector.IsDBNull(12) ? string.Empty : lector.GetString(12),
                    CorreoElectronico = lector.IsDBNull(13) ? string.Empty : lector.GetString(13),
                    Foto = lector.IsDBNull(15) ? null : lector.GetFieldValue<byte[]>(15)
                };

                filas.Add(new FilaSolicitud(
                    lector.GetInt32(0),
                    lector.GetDateTime(1),
                    beneficiario.Apellido,
                    beneficiario.Nombre,
                    beneficiario.Dni,
                    beneficiario.Localidad,
                    lector.GetString(8),
                    lector.GetInt32(14),
                    lector.GetString(9),
                    lector.GetString(10),
                    beneficiario));
            }

            return filas;
        }

        private static void AgregarFiltro(
            FlowLayoutPanel barra, string nombre, Control campo)
        {
            var grupo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0, 0, 10, 4)
            };

            grupo.Controls.Add(new Label { Text = nombre, AutoSize = true });
            grupo.Controls.Add(campo);
            barra.Controls.Add(grupo);
        }

        private static DataGridViewTextBoxColumn Columna(
            string titulo, string propiedad, float ancho, string formato = "")
        {
            return new DataGridViewTextBoxColumn
            {
                HeaderText = titulo,
                DataPropertyName = propiedad,
                SortMode = DataGridViewColumnSortMode.Programmatic,
                FillWeight = ancho,
                DefaultCellStyle = new DataGridViewCellStyle { Format = formato }
            };
        }
    }
}