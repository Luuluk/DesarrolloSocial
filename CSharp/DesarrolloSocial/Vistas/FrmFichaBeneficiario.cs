using System;
using System.Drawing;
using System.IO;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using DesarrolloSocial.Datos;
using DesarrolloSocial.Modelos;

namespace DesarrolloSocial.Vistas
{
    internal class FrmFichaBeneficiario : Form
    {
        private static readonly Color Azul = Color.FromArgb(29, 91, 155);
        private static readonly Color Verde = Color.FromArgb(27, 111, 75);
        private static readonly Color Rojo = Color.FromArgb(164, 52, 62);

        private readonly BeneficiarioRepositorio repositorio = new();

        public FrmFichaBeneficiario(Beneficiario beneficiario, bool esAdministrador = false, int? solicitudInicial = null)
        {
            Text = "Ficha del beneficiario";
            ClientSize = new Size(800, 650);
            MinimumSize = new Size(755, 620);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(244, 247, 251);

            var encabezado = new Panel
            {
                Height = 72,
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(26, 53, 86)
            };

            encabezado.Controls.Add(new Label
            {
                Left = 20,
                Top = 12,
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Text = $"{beneficiario.Nombre} {beneficiario.Apellido}"
            });

            encabezado.Controls.Add(new Label
            {
                Left = 20,
                Top = 42,
                AutoSize = true,
                ForeColor = Color.White,
                Text = $"DNI: {beneficiario.Dni}  ·  {beneficiario.Localidad}"
            });

            var btnRegistrar = CrearBoton("Agregar solicitud", 20, 174, 150, Azul);
            var btnEliminarPersona = CrearBoton("Eliminar beneficiario", 182, 174, 170, Rojo);
            btnEliminarPersona.Visible = esAdministrador;
            var lblHistorial = new Label
            {
                Left = 20,
                Top = 250,
                AutoSize = true,
                Text = "Historial de solicitudes"
            };

            var grilla = new DataGridView
            {
                Left = 20,
                Top = 272,
                Width = 760,
                Height = 308,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                BackgroundColor = Color.White,
                RowHeadersVisible = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            grilla.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(235, 241, 248);

            grilla.Columns.AddRange(
                Columna("Fecha", nameof(SolicitudResumen.Fecha), 100, "dd/MM/yyyy HH:mm"),
                Columna("Tipo de ayuda", nameof(SolicitudResumen.TipoAyuda), 85),
                Columna("Descripción", nameof(SolicitudResumen.Descripcion), 145),
                Columna("Estado", nameof(SolicitudResumen.Estado), 75),
                Columna("Fecha de entrega", nameof(SolicitudResumen.FechaEntrega),
                    100, "dd/MM/yyyy HH:mm"));


            var contacto = new Label
            {
                Left = 20,
                Top = 88,
                Width = 650,
                Height = 73,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = $"Domicilio: {MostrarDato(beneficiario.Domicilio)}\n" +
                       $"Teléfono: {MostrarDato(beneficiario.Telefono)}\n" +
                       $"Correo: {MostrarDato(beneficiario.CorreoElectronico)}"
            };
            var foto = new PictureBox
            {
                Left = 688,
                Top = 84,
                Width = 92,
                Height = 114,
                SizeMode = PictureBoxSizeMode.Zoom,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "Foto carnet",
                Visible = beneficiario.Foto is not null
            };
            var btnFoto = CrearBoton("Agregar foto carnet", 610, 205, 170, Azul);
            btnFoto.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            void MostrarFoto(byte[] archivo)
            {
                using var memoria = new MemoryStream(archivo);
                using var imagen = Image.FromStream(memoria);
                var anterior = foto.Image;
                foto.Image = new Bitmap(imagen);
                anterior?.Dispose();
                foto.Visible = true;
                btnFoto.Text = "Cambiar foto carnet";
            }

            Disposed += (s, e) => foto.Image?.Dispose();
            if (beneficiario.Foto is byte[] archivo)
            {
                try { MostrarFoto(archivo); }
                catch (ArgumentException) { foto.Visible = false; }
            }

            btnFoto.Click += async (s, e) =>
            {
                if (FrmCrearBeneficiario.ElegirFoto(this) is not byte[] elegida)
                    return;

                btnFoto.Enabled = false;
                try
                {
                    bool guardada = await repositorio.GuardarFotoAsync(beneficiario.Id, elegida);
                    if (IsDisposed) return;
                    if (!guardada)
                    {
                        AvisoVisual.Mostrar(this, "Foto carnet", "El beneficiario ya no está disponible.");
                        return;
                    }

                    beneficiario.Foto = elegida;
                    MostrarFoto(elegida);
                }
                catch (Exception ex)
                {
                    if (!IsDisposed) AvisoVisual.Mostrar(this, "No se pudo cargar la foto", ex.Message);
                }
                finally
                {
                    if (!IsDisposed) btnFoto.Enabled = true;
                }
            };

            var btnVerSolicitud = CrearBoton("Ver solicitud", 20, 598, 125, Azul);
            btnVerSolicitud.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            var btnEliminar = CrearBoton("Eliminar pendiente", 155, 598, 145, Rojo);
            btnEliminar.Visible = esAdministrador;
            btnEliminar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;


            bool operacionEnCurso = true;
            bool historialCargado = false;

            SolicitudResumen? SolicitudSeleccionada()
            {
                return grilla.SelectedRows.Count == 1
                    ? grilla.SelectedRows[0].DataBoundItem as SolicitudResumen
                    : null;
            }

            void ActualizarBotones()
            {
                var seleccion = SolicitudSeleccionada();
                bool disponible = !operacionEnCurso && historialCargado;
                btnEliminarPersona.Enabled = esAdministrador && disponible;

                btnRegistrar.Enabled = disponible;
                btnVerSolicitud.Enabled = disponible && seleccion is not null;
                btnEliminar.Enabled = esAdministrador && disponible &&
                    seleccion is { Estado: "Pendiente", FechaEntrega: null };
            }

            async Task CargarHistorialAsync()
            {
                historialCargado = false;
                var solicitudes = await repositorio.ListarSolicitudesAsync(beneficiario.Id);

                if (IsDisposed)
                {
                    return;
                }

                grilla.DataSource = solicitudes;
                grilla.ClearSelection();
                if (solicitudInicial is int id)
                {
                    solicitudInicial = null;
                    foreach (DataGridViewRow fila in grilla.Rows)
                    {
                        if (fila.DataBoundItem is SolicitudResumen pedido && pedido.Id == id)
                        {
                            grilla.CurrentCell = fila.Cells[0];
                            fila.Selected = true;
                            break;
                        }
                    }
                }
                lblHistorial.Text = $"Historial de solicitudes ({solicitudes.Count})";
                historialCargado = true;
            }

            async Task GuardarYActualizarAsync(
                Func<Task<bool>> guardar,
                string avisoSinCambio)
            {
                operacionEnCurso = true;
                ActualizarBotones();

                bool guardado = false;

                try
                {
                    guardado = await guardar();

                    if (IsDisposed)
                    {
                        return;
                    }

                    await CargarHistorialAsync();

                    if (!guardado && !IsDisposed)
                    {
                        MessageBox.Show(this, avisoSinCambio, "Solicitud");
                    }
                }
                catch (Exception ex)
                {
                    if (!IsDisposed)
                    {
                        string mensaje = guardado
                            ? "El cambio se guardó. Volvé a abrir la ficha para actualizar el historial."
                            : ex.Message;

                        MessageBox.Show(this, mensaje, "Solicitud");
                    }
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        operacionEnCurso = false;
                        ActualizarBotones();
                    }
                }
            }

            Shown += async (sender, e) =>
            {
                try
                {
                    await CargarHistorialAsync();
                }
                catch (Exception ex)
                {
                    if (!IsDisposed)
                    {
                        MessageBox.Show(this, ex.Message, "No se pudo cargar la ficha");
                    }
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        operacionEnCurso = false;
                        ActualizarBotones();
                    }
                }
            };

            btnRegistrar.Click += async (sender, e) =>
            {
                using var solicitud = new FrmNuevaSolicitud(beneficiario);
                if (solicitud.ShowDialog(this) == DialogResult.OK)
                {
                    await GuardarYActualizarAsync(
                        () => Task.FromResult(true), "No se pudo actualizar el historial.");
                }
            };

            btnEliminarPersona.Click += async (_, _) =>
            {
                if (!esAdministrador || operacionEnCurso || !historialCargado)
                    return;
                operacionEnCurso = true;
                ActualizarBotones();
                try
                {
                    var historial = await repositorio.ListarSolicitudesAsync(beneficiario.Id);
                    if (IsDisposed) return;
                    if (historial.Count > 0)
                    {
                        AvisoVisual.Mostrar(this, "Registro conservado", "Esta persona no se puede borrar porque tiene historial.");
                        return;
                    }
                    if (!AvisoVisual.Mostrar(this, "Eliminar beneficiario",
                        $"¿Querés eliminar a {beneficiario.Nombre} {beneficiario.Apellido}?", confirmar: true))
                        return;
                    if (await repositorio.EliminarBeneficiarioSinHistorialAsync(beneficiario.Id))
                    {
                        if (!IsDisposed) DialogResult = DialogResult.OK;
                    }
                    else if (!IsDisposed)
                    {
                        AvisoVisual.Mostrar(this, "Registro conservado",
                            "Esta persona no se puede borrar porque tiene historial o ya no está disponible.");
                    }
                }
                catch (Exception ex)
                {
                    if (!IsDisposed) AvisoVisual.Mostrar(this, "No se pudo eliminar", ex.Message);
                }
                finally
                {
                    operacionEnCurso = false;
                    if (!IsDisposed) ActualizarBotones();
                }
            };

            async Task AprobarAsync()
            {
                if (esAdministrador) return;

                if (SolicitudSeleccionada() is not { Estado: "Pendiente" } solicitud)
                {
                    return;
                }

                var motivo = PedirDatos(
                    $"Aprobar solicitud N.º {solicitud.Id}",
                    "Motivo de aprobación", "Confirmar aprobación", incluirMonto: false);
                if (motivo is { } aprobacion)
                {
                    await GuardarYActualizarAsync(
                        () => repositorio.ResolverSolicitudAsync(solicitud.Id, beneficiario.Id,
                            aprobar: true, motivoAprobacion: aprobacion.Texto),
                        "La solicitud ya no está pendiente.");
                }
            }

            async Task RechazarAsync()
            {
                if (esAdministrador) return;

                var solicitud = SolicitudSeleccionada();

                if (solicitud is null)
                {
                    return;
                }

                if (solicitud.Estado == "Rechazada")
                {
                    string motivo = string.IsNullOrWhiteSpace(solicitud.MotivoRechazo)
                        ? "Esta solicitud se rechazó sin un motivo registrado."
                        : solicitud.MotivoRechazo;

                    MessageBox.Show(this, motivo, $"Motivo de rechazo · Solicitud N.º {solicitud.Id}");
                    return;
                }

                if (solicitud.Estado != "Pendiente")
                {
                    return;
                }

                var datos = PedirDatos(
                    $"Rechazar solicitud N.º {solicitud.Id}",
                    "Motivo del rechazo",
                    "Confirmar rechazo",
                    incluirMonto: false);

                if (datos is { } rechazo)
                {
                    await GuardarYActualizarAsync(
                        () => repositorio.ResolverSolicitudAsync(
                            solicitud.Id, beneficiario.Id,
                            aprobar: false, motivoRechazo: rechazo.Texto),
                        "La solicitud ya no está pendiente.");
                }
            }

            async Task EntregarAsync()
            {
                if (SolicitudSeleccionada() is not { Estado: "Aprobada" } solicitud)
                {
                    return;
                }

                if (solicitud.FechaEntrega is DateTime fecha)
                {
                    string monto = solicitud.MontoEntrega is decimal importe
                        ? FormatearMonto(importe)
                        : "Sin monto registrado";

                    MessageBox.Show(
                        this,
                        $"Fecha: {fecha:dd/MM/yyyy HH:mm}\n" +
                        $"Descripción: {solicitud.DescripcionEntrega}\nMonto: {monto}",
                        "Entrega registrada");

                    return;
                }

                var datos = PedirDatos(
                    "Registrar entrega", "¿Qué se entregó?", "Guardar", incluirMonto: true);

                if (datos is { } entrega)
                {
                    await GuardarYActualizarAsync(
                        () => repositorio.RegistrarEntregaAsync(
                            solicitud.Id, beneficiario.Id, entrega.Texto, entrega.Monto),
                        "La solicitud ya tiene una entrega o dejó de estar aprobada.");
                }
            }

            btnEliminar.Click += async (sender, e) =>
            {
                if (!esAdministrador || operacionEnCurso ||
                    SolicitudSeleccionada() is not { Estado: "Pendiente", FechaEntrega: null } solicitud)
                {
                    return;
                }

                var respuesta = MessageBox.Show(
                    this, $"¿Eliminar definitivamente la solicitud pendiente N.º {solicitud.Id}?",
                    "Eliminar solicitud", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

                if (respuesta == DialogResult.Yes)
                {
                    await GuardarYActualizarAsync(
                        () => repositorio.EliminarSolicitudPendienteAsync(solicitud.Id, beneficiario.Id),
                        "La solicitud cambió o ya no está disponible.");
                }
            };

            async Task VerSolicitudAsync()
            {
                if (operacionEnCurso || SolicitudSeleccionada() is not { } solicitud)
                    return;
                using var detalle = new Form
                {
                    Text = $"Solicitud N.º {solicitud.Id}",
                    ClientSize = new Size(610, 345),
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog
                };
                string montoPedido = solicitud.MontoSolicitado is decimal pedido
                    ? FormatearMonto(pedido) : "Sin monto definido";
                string montoEntrega = solicitud.MontoEntrega is decimal importe
                    ? FormatearMonto(importe) : "Sin monto registrado";
                string motivo = solicitud.Estado == "Aprobada"
                    ? MostrarDato(solicitud.MotivoAprobacion ?? string.Empty)
                    : MostrarDato(solicitud.MotivoRechazo ?? string.Empty);

                detalle.Controls.Add(new TextBox
                {
                    Left = 18,
                    Top = 18,
                    Width = 574,
                    Height = 255,
                    ReadOnly = true,
                    Multiline = true,
                    ScrollBars = ScrollBars.Vertical,
                    Text = $"Estado: {solicitud.Estado}\r\nFecha: {solicitud.Fecha:dd/MM/yyyy HH:mm}\r\n" +
                           $"Tipo de ayuda: {solicitud.TipoAyuda}\r\nMonto solicitado: {montoPedido}\r\n\r\n" +
                           $"Descripción: {solicitud.Descripcion}\r\n\r\nMotivo: {motivo}\r\n" +
                           $"Entrega: {solicitud.DescripcionEntrega ?? "Sin entrega registrada"}\r\nMonto entregado: {montoEntrega}"
                });

                if (!esAdministrador && solicitud.Estado == "Pendiente")
                {
                    var aprobar = CrearBoton("Aprobar", 18, 289, 110, Verde);
                    aprobar.DialogResult = DialogResult.Yes;
                    var rechazar = CrearBoton("Rechazar", 138, 289, 110, Rojo);
                    rechazar.DialogResult = DialogResult.No;
                    detalle.Controls.AddRange(new Control[] { aprobar, rechazar });
                }
                else if (solicitud.Estado == "Aprobada" && solicitud.FechaEntrega is null)
                {
                    var entregar = CrearBoton("Registrar entrega", 18, 289, 150, Azul);
                    entregar.DialogResult = DialogResult.Retry;
                    detalle.Controls.Add(entregar);
                }

                switch (detalle.ShowDialog(this))
                {
                    case DialogResult.Yes: await AprobarAsync(); break;
                    case DialogResult.No: await RechazarAsync(); break;
                    case DialogResult.Retry: await EntregarAsync(); break;
                }
            }
            btnVerSolicitud.Click += async (sender, e) => await VerSolicitudAsync();
            grilla.CellDoubleClick += async (sender, e) => { if (e.RowIndex >= 0) await VerSolicitudAsync(); };
            grilla.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex >= 0 && grilla.Rows[e.RowIndex].DataBoundItem
                    is SolicitudResumen { Estado: "Pendiente" } && !grilla.Rows[e.RowIndex].Selected)
                    e.CellStyle!.BackColor = grilla.BackgroundColor.GetBrightness() < 0.4f
                        ? Color.FromArgb(56, 49, 36) : Color.FromArgb(255, 246, 225);
            };

            grilla.SelectionChanged += (sender, e) => ActualizarBotones();

            Controls.AddRange(new Control[]
            {
                encabezado,
                btnRegistrar, btnEliminarPersona, lblHistorial, grilla,
                contacto, foto, btnFoto, btnVerSolicitud, btnEliminar
            });

            grilla.StandardTab = true;
            NavegacionTeclado.Ordenar(btnFoto, btnRegistrar, btnEliminarPersona, grilla, btnVerSolicitud, btnEliminar);
            ActualizarBotones();
        }

        private (string Texto, decimal? Monto)? PedirDatos(
            string titulo, string etiqueta, string accion, bool incluirMonto)
        {
            int posicionBotones = incluirMonto ? 180 : 120;

            using var ventana = new Form
            {
                Text = titulo,
                ClientSize = new Size(420, posicionBotones + 50),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblTexto = new Label
            {
                Left = 16,
                Top = 15,
                AutoSize = true,
                Text = etiqueta
            };

            var txtTexto = new TextBox
            {
                Left = 16,
                Top = 38,
                Width = 388,
                Height = 65,
                Multiline = true,
                MaxLength = 500,
                ScrollBars = ScrollBars.Vertical
            };

            var btnGuardar = new Button
            {
                Left = 16,
                Top = posicionBotones,
                Width = 135,
                Text = accion
            };

            var btnCancelar = new Button
            {
                Left = 161,
                Top = posicionBotones,
                Width = 100,
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel
            };

            ventana.Controls.AddRange(new Control[]
            {
                lblTexto, txtTexto, btnGuardar, btnCancelar
            });

            TextBox? txtMonto = null;

            if (incluirMonto)
            {
                var lblMonto = new Label
                {
                    Left = 16,
                    Top = 117,
                    AutoSize = true,
                    Text = "Monto opcional en pesos, sin puntos ni comas"
                };

                txtMonto = new TextBox { Left = 16, Top = 140, Width = 180 };
                ventana.Controls.Add(lblMonto);
                ventana.Controls.Add(txtMonto);
            }

            (string Texto, decimal? Monto)? resultado = null;

            btnGuardar.Click += (sender, e) =>
            {
                string texto = txtTexto.Text.Trim();

                if (texto.Length == 0)
                {
                    MessageBox.Show(ventana, incluirMonto
                        ? "Escribí qué se entregó."
                        : "Escribí el motivo del rechazo.");
                    txtTexto.Focus();
                    return;
                }

                decimal? monto = null;
                string textoMonto = txtMonto?.Text.Trim() ?? string.Empty;

                if (textoMonto.Length > 0)
                {
                    if (!decimal.TryParse(
                            textoMonto, NumberStyles.None,
                            CultureInfo.InvariantCulture, out decimal importe)
                        || importe < 0 || importe > 9999999999.99m
                        || decimal.Round(importe, 2) != importe)
                    {
                        MessageBox.Show(
                            ventana,
                            "Ingresá pesos enteros, sin puntos ni comas.");
                        txtMonto?.Focus();
                        return;
                    }

                    monto = importe;
                }

                resultado = (texto, monto);
                ventana.DialogResult = DialogResult.OK;
            };

            ventana.AcceptButton = btnGuardar;
            ventana.CancelButton = btnCancelar;
            ventana.ActiveControl = txtTexto;

            return ventana.ShowDialog(this) == DialogResult.OK ? resultado : null;
        }

        private static string FormatearMonto(decimal monto)
        {
            return "$ " + monto.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string MostrarDato(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? "Sin cargar" : valor;
        }

        private static DataGridViewTextBoxColumn Columna(
            string titulo, string propiedad, float peso, string formato = "")
        {
            return new DataGridViewTextBoxColumn
            {
                HeaderText = titulo,
                DataPropertyName = propiedad,
                FillWeight = peso,
                DefaultCellStyle = new DataGridViewCellStyle { Format = formato }
            };
        }

        private static Button CrearBoton(
            string texto, int izquierda, int arriba, int ancho, Color color)
        {
            var boton = new Button
            {
                Text = texto,
                Left = izquierda,
                Top = arriba,
                Width = ancho,
                Height = 34,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false
            };

            boton.FlatAppearance.BorderSize = 0;
            return boton;
        }
    }
}
