using DesarrolloSocial.Modelos;

namespace DesarrolloSocial.Vistas;

internal sealed class AvisosCamposBeneficiario
{
    internal const string NombreEtiqueta = "AvisoCampoBeneficiario";

    private readonly Dictionary<string, (Control Campo, Label Aviso)> campos = new();

    internal Label Asociar(string nombre, Control campo)
    {
        var aviso = new Label
        {
            Name = NombreEtiqueta,
            AutoEllipsis = true,
            ForeColor = Color.Firebrick,
            Margin = Padding.Empty
        };
        campos.Add(nombre, (campo, aviso));
        if (campo is ComboBox selector)
            selector.SelectedIndexChanged += (_, _) => aviso.Text = string.Empty;
        else
            campo.TextChanged += (_, _) => aviso.Text = string.Empty;
        return aviso;
    }

    internal void Limpiar()
    {
        foreach (var (_, aviso) in campos.Values)
            aviso.Text = string.Empty;
    }

    internal bool Mostrar(IEnumerable<ErrorBeneficiario> errores)
    {
        Limpiar();
        Control? primero = null;
        foreach (var error in errores)
        {
            var (campo, aviso) = campos[error.Campo];
            aviso.Text = error.Mensaje;
            primero ??= campo;
        }
        primero?.Focus();
        return primero is not null;
    }
}
