namespace DesarrolloSocial.Modelos;

internal sealed record SesionUsuario(int Id, string Nombre, string Rol)
{
    internal bool EsAdministrador => Rol == "Administrador";
}
