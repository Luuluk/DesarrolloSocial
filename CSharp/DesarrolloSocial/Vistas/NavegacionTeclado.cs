namespace DesarrolloSocial.Vistas;

internal static class NavegacionTeclado
{
    internal static void Ordenar(params Control[] controles)
    {
        for (int indice = 0; indice < controles.Length; indice++)
            controles[indice].TabIndex = indice;
    }
}
