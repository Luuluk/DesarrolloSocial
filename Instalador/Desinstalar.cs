using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Desinstalar
{
    [STAThread]
    private static int Main()
    {
        Application.EnableVisualStyles();
        string titulo = RegistroInstalacion.Titulo;
        if (MessageBox.Show("¿Querés desinstalar Desarrollo Social de esta cuenta de Windows? Se conservarán la base y la conexión guardada.",
            titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return 1;

        try
        {
            foreach (Process proceso in Process.GetProcessesByName("DesarrolloSocial"))
            {
                using (proceso)
                {
                    if (!proceso.HasExited)
                        throw new IOException("Cerrá Desarrollo Social antes de desinstalarlo.");
                }
            }

            string carpeta = Path.GetFullPath(RegistroInstalacion.CarpetaAplicacion);
            if (Directory.Exists(carpeta))
            {
                if ((File.GetAttributes(carpeta) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("La carpeta de instalación es un vínculo. Revisá su ubicación.");
                Directory.Delete(carpeta, true);
            }

            string menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            File.Delete(Path.Combine(menu, titulo + ".lnk"));
            string menuAnterior = Path.Combine(menu, titulo);
            if (Directory.Exists(menuAnterior))
            {
                File.Delete(Path.Combine(menuAnterior, "Desarrollo Social.lnk"));
                if (Directory.GetFileSystemEntries(menuAnterior).Length == 0)
                    Directory.Delete(menuAnterior);
            }

            Registry.CurrentUser.DeleteSubKeyTree(RegistroInstalacion.Clave, false);
            MessageBox.Show("Desarrollo Social se desinstaló. La base de MariaDB quedó guardada.", titulo);
            return 0;
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
