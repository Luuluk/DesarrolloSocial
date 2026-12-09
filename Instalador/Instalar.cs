using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

internal static class Instalar
{
    private const string Titulo = "Desarrollo Social de Guaminí";
    private const string Aplicacion = "DesarrolloSocial.exe";

    [STAThread]
    private static int Main()
    {
        Application.EnableVisualStyles();
        if (!Environment.Is64BitOperatingSystem || Environment.OSVersion.Platform != PlatformID.Win32NT)
        {
            MessageBox.Show("Se requiere Windows de 64 bits.", Titulo);
            return 1;
        }

        if (MessageBox.Show(
            "Se instalará Desarrollo Social en tu cuenta de Windows. Tené a mano el puerto, el usuario y la contraseña de tu conexión local a MariaDB en DBeaver.",
            Titulo, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
            return 1;

        try
        {
            string programas = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");
            string destino = Path.Combine(programas, "DesarrolloSocialGuamini");
            string sufijo = Guid.NewGuid().ToString("N");
            string temporal = destino + ".instalacion-" + sufijo;
            string anterior = destino + ".anterior-" + sufijo;
            Directory.CreateDirectory(temporal);
            try
            {
                Extraer(temporal);
                if (Directory.Exists(destino))
                    Directory.Move(destino, anterior);
                bool confirmado = false;
                try
                {
                    Directory.Move(temporal, destino);
                    using (Process configuracion = Abrir(destino, "--configurar-instalacion"))
                    {
                        configuracion.WaitForExit();
                        if (configuracion.ExitCode != 0)
                            return 1;
                    }
                    confirmado = true;
                }
                finally
                {
                    if (!confirmado)
                    {
                        if (Directory.Exists(destino))
                            Directory.Move(destino, temporal);
                        if (Directory.Exists(anterior))
                            Directory.Move(anterior, destino);
                    }
                }
                Eliminar(anterior);
                try
                {
                    CrearAccesoDirecto(destino);
                }
                catch (Exception error)
                {
                    MessageBox.Show("La aplicación se instaló en " + destino + ". No se pudo crear el acceso directo.\n\n" + error.Message, Titulo);
                }
                if (MessageBox.Show("Instalación completa. ¿Querés abrir Desarrollo Social?", Titulo,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    using (Abrir(destino, "")) { }
                }
                return 0;
            }
            finally
            {
                Eliminar(temporal);
            }
        }
        catch (Exception error)
        {
            MessageBox.Show("No se pudo completar la instalación. Si Desarrollo Social está abierto, cerralo y volvé a intentar.\n\n" + error.Message,
                Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static void Extraer(string destino)
    {
        using (Stream datos = Assembly.GetExecutingAssembly().GetManifestResourceStream("Aplicacion.zip"))
        using (ZipArchive paquete = new ZipArchive(datos, ZipArchiveMode.Read))
            paquete.ExtractToDirectory(destino);
    }

    private static Process Abrir(string destino, string argumentos)
    {
        return Process.Start(new ProcessStartInfo(Path.Combine(destino, Aplicacion), argumentos)
        {
            WorkingDirectory = destino,
            UseShellExecute = false
        });
    }

    private static void CrearAccesoDirecto(string destino)
    {
        string menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic acceso = shell.CreateShortcut(Path.Combine(menu, Titulo + ".lnk"));
        acceso.TargetPath = Path.Combine(destino, Aplicacion);
        acceso.WorkingDirectory = destino;
        acceso.Save();
    }

    private static void Eliminar(string carpeta)
    {
        if (!Directory.Exists(carpeta))
            return;
        try { Directory.Delete(carpeta, true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
