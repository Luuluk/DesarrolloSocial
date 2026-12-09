using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DesarrolloSocial.Controladores
{
    internal static class BackupControlador
    {
        // Si Windows no encuentra el programa, poné acá la ruta completa.
        // Ejemplo: @"C:\Program Files\MariaDB 11.4\bin\mariadb-dump.exe"
        private const string Ejecutable = "mariadb-dump.exe";

        internal static void AgregarAlMenu(
            Form ventana,
            MenuStrip menu,
            bool esAdministrador,
            Func<string, Task> crearBackup)
        {
            if (!esAdministrador)
                return;

            var opcion = new ToolStripMenuItem("Copia de seguridad");

            opcion.Click += async (s, e) =>
            {
                using var dialogo = new SaveFileDialog
                {
                    Title = "Guardar copia de seguridad",
                    Filter = "Copia SQL (*.sql)|*.sql",
                    DefaultExt = "sql",
                    AddExtension = true,
                    FileName = $"desarrollo_social_{DateTime.Now:yyyy-MM-dd_HHmmss}.sql"
                };

                if (dialogo.ShowDialog(ventana) != DialogResult.OK)
                    return;

                opcion.Enabled = false;
                try
                {
                    await crearBackup(dialogo.FileName);

                    if (!ventana.IsDisposed)
                    {
                        MessageBox.Show(ventana,
                            $"Copia guardada en:\n{dialogo.FileName}",
                            "Copia de seguridad",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    if (!ventana.IsDisposed)
                    {
                        MessageBox.Show(ventana,
                            ex.Message,
                            "No se pudo crear la copia",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
                finally
                {
                    if (!ventana.IsDisposed)
                        opcion.Enabled = true;
                }
            };

            menu.Items.Add(opcion);
        }

        internal static async Task ExportarAsync(
            string destino,
            string servidor,
            uint puerto,
            string usuario,
            string contrasena,
            string baseDeDatos)
        {
            if (string.IsNullOrWhiteSpace(baseDeDatos))
                throw new InvalidOperationException("La conexión no indica el nombre de la base.");

            string temporal = $"{destino}.{Guid.NewGuid():N}.tmp";

            var inicio = new ProcessStartInfo
            {
                FileName = Ejecutable,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };

            inicio.ArgumentList.Add("--protocol=tcp");
            inicio.ArgumentList.Add($"--host={servidor}");
            inicio.ArgumentList.Add($"--port={puerto}");
            inicio.ArgumentList.Add($"--user={usuario}");
            inicio.ArgumentList.Add("--single-transaction");
            inicio.ArgumentList.Add("--quick");
            inicio.ArgumentList.Add("--hex-blob");
            inicio.ArgumentList.Add($"--result-file={temporal}");
            inicio.ArgumentList.Add("--");
            inicio.ArgumentList.Add(baseDeDatos);

            // La contraseña se le pasa al proceso y no va en los argumentos.
            inicio.Environment["MYSQL_PWD"] = contrasena;

            try
            {
                using var proceso = Process.Start(inicio)
                    ?? throw new InvalidOperationException("No se pudo iniciar mariadb-dump.");

                var lecturaError = proceso.StandardError.ReadToEndAsync();
                await proceso.WaitForExitAsync();
                string error = await lecturaError;

                if (proceso.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        string.IsNullOrWhiteSpace(error)
                            ? "MariaDB no pudo exportar la base de datos."
                            : error.Trim());
                }

                if (!File.Exists(temporal) || new FileInfo(temporal).Length == 0)
                    throw new IOException("El archivo generado está vacío.");

                File.Move(temporal, destino, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporal))
                    File.Delete(temporal);
            }
        }
    }
}