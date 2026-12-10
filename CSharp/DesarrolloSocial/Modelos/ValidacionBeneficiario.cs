using System.Net.Mail;
using System.Text;

namespace DesarrolloSocial.Modelos;

internal static class ValidacionBeneficiario
{
    internal static (string Campo, string Mensaje)? Revisar(Beneficiario persona, bool validarDni = true)
    {
        if (validarDni && (!SoloDigitos(persona.Dni) || persona.Dni.Length > 8))
            return (nameof(persona.Dni), "Ingresá un DNI de hasta 8 dígitos, sin letras, puntos ni espacios.");
        if (!EsNombre(persona.Nombre))
            return (nameof(persona.Nombre), "Ingresá un nombre con solo letras, sin espacios ni números.");
        if (!EsNombre(persona.Apellido, permitirEspacios: true))
            return (nameof(persona.Apellido), "Ingresá un apellido con letras y espacios, sin números.");
        if (persona.LocalidadId is null or <= 0)
            return (nameof(persona.Localidad), "Elegí una localidad.");
        if (string.IsNullOrWhiteSpace(persona.Domicilio))
            return (nameof(persona.Domicilio), "Completá el domicilio.");
        if (!SoloDigitos(persona.Telefono))
            return (nameof(persona.Telefono), "Ingresá el teléfono con solo dígitos, sin +54 9, espacios ni guiones.");
        if (!MailAddress.TryCreate(persona.CorreoElectronico, out var correo) ||
            !string.Equals(correo.Address, persona.CorreoElectronico, StringComparison.OrdinalIgnoreCase))
            return (nameof(persona.CorreoElectronico), "Ingresá un correo electrónico válido.");
        return null;
    }

    private static bool SoloDigitos(string texto) =>
        texto.Length > 0 && texto.All(c => c is >= '0' and <= '9');

    private static bool EsNombre(string texto, bool permitirEspacios = false) =>
        !string.IsNullOrWhiteSpace(texto) &&
        texto.Normalize(NormalizationForm.FormC).All(c => char.IsLetter(c) || (permitirEspacios && c == ' '));
}
