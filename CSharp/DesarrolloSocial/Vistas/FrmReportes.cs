using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DesarrolloSocial.Datos;
using MySqlConnector;

namespace DesarrolloSocial.Vistas
{
    internal sealed class FrmReportes : Form
    {
        private sealed record Fila(int Id, string Apellido, string Nombre, string Dni,
            string Localidad, long Cantidad, decimal Monto);

        private readonly BeneficiarioRepositorio repo = new();
        private readonly ComboBox reporte = new() { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox tipo = new()
        {
            Width = 180,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TipoAyuda.Nombre)
        };
        private const int OpcionRango = 13;

        private readonly ComboBox mes = new() { Width = 145, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown año = new() { Width = 80, Minimum = 1900, Maximum = 9998 };
        private readonly DateTimePicker desde = new() { Format = DateTimePickerFormat.Short, Width = 125 };
        private readonly DateTimePicker hasta = new() { Format = DateTimePickerFormat.Short, Width = 125 };
        private readonly Button consultar = new() { Text = "Consultar", AutoSize = true, Enabled = false };
        private readonly Button ver = new() { Text = "Ver beneficiario", AutoSize = true, Enabled = false };
        private readonly Button alta = new() { Text = "Agregar solicitud", AutoSize = true, Enabled = false };
        private readonly ComboBox tipoGrafico = new()
        {
            Width = 100,
            DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "Tipo de gráfico"
        };
        private readonly Label resumen = new() { AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
        private readonly DataGridView tabla = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        private readonly Panel grafico = new()
        {
            Name = "GraficoReportes",
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            AccessibleName = "Gráfico del reporte"
        };
        private List<(string Etiqueta, decimal Valor)> barras = new();
        private bool mostrandoMonto;
        private bool mostrandoEstados;
        private bool ocupado;
        private readonly bool esAdministrador;

        public FrmReportes(bool soloGraficos = false, bool esAdministrador = false)
        {
            this.esAdministrador = esAdministrador;
            Text = soloGraficos ? "Gráficos de ayudas" : "Reportes";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(930, 635);
            MinimumSize = new Size(800, 520);

            reporte.Items.AddRange(new[]
            {
                "Ayudas entregadas", "Beneficiarios con más solicitudes", "Montos registrados",
                "Solicitudes por estado"
            });
            reporte.SelectedIndex = 0;
            mes.Items.Add("Todo el año");
            mes.Items.AddRange(CultureInfo.GetCultureInfo("es-AR").DateTimeFormat.MonthNames
                .Take(12).ToArray());
            mes.Items.Add("Rango de fechas");
            mes.SelectedIndex = 0;
            año.Value = DateTime.Today.Year;

            var filtros = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            AgregarCampo(filtros, "Reporte", reporte);
            AgregarCampo(filtros, "Tipo de ayuda", tipo);
            AgregarCampo(filtros, "Período", mes);
            var filtroAño = AgregarCampo(filtros, "Año", año);
            var filtroDesde = AgregarCampo(filtros, "Desde", desde);
            var filtroHasta = AgregarCampo(filtros, "Hasta", hasta);
            desde.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            hasta.Value = DateTime.Today;

            void ActualizarFiltros()
            {
                bool rangoPersonalizado = mes.SelectedIndex == OpcionRango;
                filtroAño.Visible = !rangoPersonalizado;
                filtroDesde.Visible = filtroHasta.Visible = rangoPersonalizado;
            }

            mes.SelectedIndexChanged += (s, e) => ActualizarFiltros();
            ActualizarFiltros();

            var acciones = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            tipoGrafico.Items.AddRange(new[] { "Barras", "Torta" });
            tipoGrafico.SelectedIndex = 0;
            tipoGrafico.SelectedIndexChanged += (s, e) => grafico.Invalidate();
            acciones.Controls.AddRange(new Control[]
            {
                consultar, ver, alta,
                new Label { Text = "Gráfico", AutoSize = true, Margin = new Padding(12, 8, 3, 0) },
                tipoGrafico, resumen
            });

            Columna("Apellido", nameof(Fila.Apellido));
            Columna("Nombre", nameof(Fila.Nombre));
            Columna("DNI", nameof(Fila.Dni));
            Columna("Localidad", nameof(Fila.Localidad));
            Columna("Cantidad", nameof(Fila.Cantidad));
            Columna("Monto registrado", nameof(Fila.Monto));
            tabla.Columns[5].DefaultCellStyle.Format = "0.##";
            var verFila = new DataGridViewButtonColumn
            {
                HeaderText = "Acción",
                Text = "Ver",
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 74
            };
            tabla.Columns.Add(verFila);
            tabla.CellContentClick += async (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == verFila.Index)
                    await AbrirBeneficiarioAsync(false);
            };

            var contenido = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(16)
            };
            contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, soloGraficos ? 42 : 58));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, soloGraficos ? 58 : 42));
            contenido.Controls.Add(filtros, 0, 0);
            contenido.Controls.Add(acciones, 0, 1);
            contenido.Controls.Add(tabla, 0, 2);
            contenido.Controls.Add(grafico, 0, 3);
            Controls.Add(contenido);

            grafico.Paint += Dibujar;
            grafico.Resize += (s, e) => grafico.Invalidate();
            tabla.SelectionChanged += (s, e) => ActualizarAcciones();
            consultar.Click += async (s, e) => await ConsultarAsync();
            ver.Click += async (s, e) => await AbrirBeneficiarioAsync(false);
            alta.Click += async (s, e) => await AbrirBeneficiarioAsync(true);

            Shown += async (s, e) =>
            {
                try
                {
                    var tipos = await repo.ListarTiposAyudaAsync();
                    if (IsDisposed) return;
                    tipos.Insert(0, new TipoAyuda(0, "Todos"));
                    tipo.DataSource = tipos;
                    consultar.Enabled = true;
                }
                catch (Exception ex)
                {
                    if (!IsDisposed) AvisoVisual.Mostrar(this, "Reportes", ex.Message);
                }
            };
        }

        private async Task ConsultarAsync()
        {
            if (ocupado || tipo.SelectedItem is not TipoAyuda ayuda || mes.SelectedIndex < 0) return;
            bool porEstado = reporte.SelectedIndex == 3;
            bool rangoPersonalizado = mes.SelectedIndex == OpcionRango;
            if (rangoPersonalizado && desde.Value.Date > hasta.Value.Date)
            {
                AvisoVisual.Mostrar(this, "Revisá las fechas", "La fecha Desde debe ser anterior o igual a Hasta.");
                return;
            }

            ocupado = true;
            consultar.Enabled = false;
            reporte.Enabled = tipo.Enabled = mes.Enabled = año.Enabled = desde.Enabled = hasta.Enabled = false;
            ActualizarAcciones();

            try
            {
                int opción = reporte.SelectedIndex;
                bool añoCompleto = mes.SelectedIndex == 0;
                DateTime inicio = rangoPersonalizado
                    ? desde.Value.Date
                    : new DateTime((int)año.Value, añoCompleto ? 1 : mes.SelectedIndex, 1);
                DateTime finExclusivo = rangoPersonalizado
                    ? hasta.Value.Date.AddDays(1)
                    : inicio.AddMonths(añoCompleto ? 12 : 1);
                var filas = porEstado
                    ? await LeerEstadosAsync(inicio, finExclusivo, ayuda.Id)
                    : await LeerAsync(inicio, finExclusivo, ayuda.Id, opción == 1);
                if (IsDisposed) return;
                mostrandoMonto = opción == 2;
                mostrandoEstados = porEstado;
                tabla.Columns[0].Visible = tabla.Columns[1].Visible = tabla.Columns[2].Visible =
                    tabla.Columns[6].Visible = !porEstado;
                tabla.Columns[3].HeaderText = porEstado ? "Estado" : "Localidad";
                tabla.Columns[4].HeaderText = opción == 1 || porEstado ? "Solicitudes" : "Entregas";
                tabla.Columns[5].Visible = opción is 0 or 2;
                tabla.DataSource = filas;
                tabla.ClearSelection();
                barras = filas.GroupBy(f => f.Localidad)
                    .Select(g => (g.Key, mostrandoMonto ? g.Sum(f => f.Monto) : g.Sum(f => f.Cantidad)))
                    .ToList();
                resumen.Text = porEstado ? $"Total de solicitudes: {filas.Sum(f => f.Cantidad)}" : mostrandoMonto
                    ? $"Beneficiarios: {filas.Count} · Total: $ {filas.Sum(f => f.Monto):0.##}"
                    : $"Beneficiarios: {filas.Count} · Total: {filas.Sum(f => f.Cantidad)}";
                resumen.Text = $"{inicio:dd/MM/yyyy} al {finExclusivo.AddDays(-1):dd/MM/yyyy} · {resumen.Text}";
                grafico.Invalidate();
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    tabla.DataSource = null;
                    barras.Clear();
                    grafico.Invalidate();
                    resumen.Text = "Consulta sin resultado";
                    AvisoVisual.Mostrar(this, "No se pudo consultar", ex.Message);
                }
            }
            finally
            {
                ocupado = false;
                if (!IsDisposed)
                {
                    consultar.Enabled = reporte.Enabled = tipo.Enabled = mes.Enabled = año.Enabled = desde.Enabled = hasta.Enabled = true;
                    ActualizarAcciones();
                }
            }
        }

        private async Task AbrirBeneficiarioAsync(bool nuevaSolicitud)
        {
            if (ocupado || mostrandoEstados || tabla.CurrentRow?.DataBoundItem is not Fila fila) return;
            ocupado = true;
            consultar.Enabled = false;
            ActualizarAcciones();

            try
            {
                var personas = await repo.ListarAsync();
                if (IsDisposed) return;
                var persona = personas.Find(p => p.Id == fila.Id);
                if (persona is null)
                {
                    AvisoVisual.Mostrar(this, "Beneficiario", "El registro ya no está disponible.");
                    return;
                }

                using Form ventana = nuevaSolicitud
                    ? new FrmNuevaSolicitud(persona)
                    : new FrmFichaBeneficiario(persona, esAdministrador);
                ventana.ShowDialog(this);
            }
            catch (Exception ex)
            {
                if (!IsDisposed) AvisoVisual.Mostrar(this, "No se pudo abrir el beneficiario", ex.Message);
            }
            finally
            {
                ocupado = false;
                if (!IsDisposed)
                {
                    consultar.Enabled = true;
                    ActualizarAcciones();
                }
            }

            if (!IsDisposed) await ConsultarAsync();
        }

        private void ActualizarAcciones()
        {
            ver.Enabled = alta.Enabled = !ocupado && !mostrandoEstados && tabla.CurrentRow?.DataBoundItem is Fila;
        }

        private static async Task<List<Fila>> LeerAsync(DateTime inicio, DateTime finExclusivo, int tipoId, bool porSolicitud)
        {
            using var conexion = BeneficiarioRepositorio.CrearConexion();
            await conexion.OpenAsync();

            string origen = porSolicitud ? "" : "INNER JOIN entregas_ayuda e ON e.solicitud_id = s.id";
            string fecha = porSolicitud ? "s.fecha" : "e.fecha";
            string monto = porSolicitud ? "CAST(0 AS DECIMAL(12,2))" : "COALESCE(SUM(e.monto), 0)";
            using var comando = new MySqlCommand($@"
                SELECT b.id, b.apellido, b.nombre, b.dni, COALESCE(l.nombre, 'Sin asignar'),
                       COUNT(*) AS cantidad, {monto} AS monto
                FROM solicitudes s
                JOIN beneficiarios b ON b.id = s.beneficiario_id
                LEFT JOIN localidades l ON l.id = b.localidad_id
                {origen}
                WHERE {fecha} >= @inicio AND {fecha} < @fin
                  AND (@tipo = 0 OR s.tipo_ayuda_id = @tipo)
                GROUP BY b.id, b.apellido, b.nombre, b.dni, l.nombre
                ORDER BY {(porSolicitud ? "cantidad DESC, " : "")}b.apellido, b.nombre, b.id", conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", finExclusivo);
            comando.Parameters.AddWithValue("@tipo", tipoId);

            var filas = new List<Fila>();
            using var lector = await comando.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                filas.Add(new Fila(lector.GetInt32(0), lector.GetString(1), lector.GetString(2),
                    lector.GetString(3), lector.GetString(4), lector.GetInt64(5), lector.GetDecimal(6)));
            }
            return filas;
        }

        private static async Task<List<Fila>> LeerEstadosAsync(DateTime inicio, DateTime finExclusivo, int tipoId)
        {
            using var conexion = BeneficiarioRepositorio.CrearConexion();
            await conexion.OpenAsync();
            using var comando = new MySqlCommand(@"
                SELECT COUNT(CASE WHEN estado = 'Pendiente' THEN 1 END),
                       COUNT(CASE WHEN estado = 'Aprobada' THEN 1 END),
                       COUNT(CASE WHEN estado = 'Rechazada' THEN 1 END)
                FROM solicitudes
                WHERE fecha >= @inicio AND fecha < @fin
                  AND (@tipo = 0 OR tipo_ayuda_id = @tipo)", conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", finExclusivo);
            comando.Parameters.AddWithValue("@tipo", tipoId);

            using var lector = await comando.ExecuteReaderAsync();
            if (!await lector.ReadAsync()) return new List<Fila>();
            return new List<Fila>
            {
                new(0, "", "", "", "Pendientes", lector.GetInt64(0), 0),
                new(0, "", "", "", "Aprobadas", lector.GetInt64(1), 0),
                new(0, "", "", "", "Rechazadas", lector.GetInt64(2), 0)
            };
        }

        private void Dibujar(object? sender, PaintEventArgs e)
        {
            if (tabla.DataSource is null) return;
            string titulo = mostrandoEstados ? "Solicitudes por estado"
                : mostrandoMonto ? "Monto por localidad" : "Cantidad por localidad";
            TextRenderer.DrawText(e.Graphics, titulo, grafico.Font, new Point(10, 7), grafico.ForeColor);
            if (barras.Count == 0)
            {
                TextRenderer.DrawText(e.Graphics, "Sin datos para los filtros seleccionados",
                    grafico.Font, new Point(10, 31), grafico.ForeColor);
                return;
            }
            if (tipoGrafico.SelectedIndex == 1)
            {
                DibujarTorta(e.Graphics);
                return;
            }

            int alto = Math.Max(13, Math.Min(28, (grafico.Height - 35) / barras.Count));
            int ancho = Math.Max(1, grafico.Width - 232);
            decimal mayor = Math.Max(1m, barras.Max(b => b.Valor));
            using var pincel = new SolidBrush(Color.FromArgb(0, 132, 172));
            for (int i = 0; i < barras.Count; i++)
            {
                var barra = barras[i];
                int y = 31 + i * alto;
                int tamaño = (int)(barra.Valor / mayor * ancho);
                TextRenderer.DrawText(e.Graphics, barra.Etiqueta, grafico.Font,
                    new Point(10, y), grafico.ForeColor);
                e.Graphics.FillRectangle(pincel, 110, y + 2, tamaño, Math.Max(3, alto - 6));
                string valor = mostrandoMonto ? $"$ {barra.Valor:0.##}" : barra.Valor.ToString("0");
                TextRenderer.DrawText(e.Graphics, valor, grafico.Font,
                    new Point(118 + tamaño, y), grafico.ForeColor);
            }
        }

        private void DibujarTorta(Graphics superficie)
        {
            decimal total = barras.Sum(barra => barra.Valor);
            if (total <= 0)
            {
                TextRenderer.DrawText(superficie, "Total cero para los filtros seleccionados",
                    grafico.Font, new Point(10, 31), grafico.ForeColor);
                return;
            }

            Color[] colores =
            {
                Color.FromArgb(0, 132, 172), Color.FromArgb(218, 135, 37),
                Color.FromArgb(36, 142, 105), Color.FromArgb(149, 93, 178),
                Color.FromArgb(194, 74, 91)
            };
            int diametro = Math.Max(1, Math.Min(grafico.Height - 40, grafico.Width / 3));
            var circulo = new Rectangle(12, 30, diametro, diametro);
            var estado = superficie.Save();
            superficie.SmoothingMode = SmoothingMode.AntiAlias;

            decimal acumulado = 0;
            for (int i = 0; i < barras.Count; i++)
            {
                var barra = barras[i];
                using var pincel = new SolidBrush(colores[i % colores.Length]);

                if (barra.Valor > 0)
                {
                    float inicio = (float)(acumulado / total * 360m);
                    acumulado += barra.Valor;
                    float fin = (float)(acumulado / total * 360m);
                    superficie.FillPie(pincel, circulo, inicio - 90f, fin - inicio);
                }

                int izquierda = circulo.Right + 24;
                int arriba = 31 + i * (grafico.Font.Height + 6);
                superficie.FillRectangle(pincel, izquierda, arriba + 3, 12, 12);
                string valor = mostrandoMonto ? $"$ {barra.Valor:0.##}" : barra.Valor.ToString("0");
                string etiqueta = $"{barra.Etiqueta} · {valor} ({barra.Valor / total:P1})";
                TextRenderer.DrawText(superficie, etiqueta, grafico.Font,
                    new Point(izquierda + 18, arriba), grafico.ForeColor);
            }

            superficie.Restore(estado);
        }

        private void Columna(string título, string propiedad)
        {
            tabla.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = título,
                DataPropertyName = propiedad
            });
        }

        private static FlowLayoutPanel AgregarCampo(FlowLayoutPanel filtros, string nombre, Control campo)
        {
            var grupo = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false
            };
            grupo.Controls.Add(new Label { Text = nombre, AutoSize = true });
            grupo.Controls.Add(campo);
            filtros.Controls.Add(grupo);
            return grupo;
        }
    }
}
