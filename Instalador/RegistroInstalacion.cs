using System;
using System.IO;
using Microsoft.Win32;

internal static class RegistroInstalacion
{
    internal const string Titulo = "Desarrollo Social de Guaminí";
    internal const string Version = "1.1.5";
    internal const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DesarrolloSocialGuamini";
    internal const string NombreCarpeta = "DesarrolloSocialGuamini";

    internal static string CarpetaAplicacion
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", NombreCarpeta);
        }
    }

    internal static void Registrar(string destino)
    {
        string soporte = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), NombreCarpeta);
        Directory.CreateDirectory(soporte);
        string desinstalador = Path.Combine(soporte, "Desinstalar.exe");
        string origen = Path.Combine(destino, "Desinstalar.exe");
        File.Copy(origen, desinstalador, true);
        File.Delete(origen);
        using (RegistryKey entrada = Registry.CurrentUser.CreateSubKey(Clave))
        {
            entrada.SetValue("DisplayName", Titulo);
            entrada.SetValue("DisplayVersion", Version);
            entrada.SetValue("InstallLocation", destino);
            entrada.SetValue("DisplayIcon", Path.Combine(destino, "DesarrolloSocial.exe"));
            entrada.SetValue("UninstallString", "\"" + desinstalador + "\"");
            entrada.SetValue("NoModify", 1, RegistryValueKind.DWord);
            entrada.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }
}
