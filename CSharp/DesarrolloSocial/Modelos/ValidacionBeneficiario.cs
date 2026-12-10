using System.Net.Mail;
using System.Text;

namespace DesarrolloSocial.Modelos;

internal sealed record ErrorBeneficiario(string Campo, string Mensaje);

internal static class ValidacionBeneficiario
{
    internal static IEnumerable<ErrorBeneficiario> Revisar(Beneficiario persona, bool validarDni = true)
    {
        if (validarDni && (!SoloDigitos(persona.Dni) || persona.Dni.Length > 8))
            yield return new(nameof(persona.Dni), "Ingresá hasta 8 dígitos.");
        if (!EsNombre(persona.Nombre))
            yield return new(nameof(persona.Nombre), string.IsNullOrWhiteSpace(persona.Nombre)
                ? "Completá el nombre." : "Ingresá solo letras, sin espacios.");
        if (!EsNombre(persona.Apellido, permitirEspacios: true))
            yield return new(nameof(persona.Apellido), string.IsNullOrWhiteSpace(persona.Apellido)
                ? "Completá el apellido." : "Ingresá el apellido con letras.");
        if (persona.LocalidadId is null or <= 0)
            yield return new(nameof(persona.Localidad), "Elegí una localidad.");
        if (string.IsNullOrWhiteSpace(persona.Domicilio))
            yield return new(nameof(persona.Domicilio), "Completá el domicilio.");
        if (!SoloDigitos(persona.Telefono))
            yield return new(nameof(persona.Telefono), "Ingresá el teléfono con solo dígitos.");
        if (!MailAddress.TryCreate(persona.CorreoElectronico, out var correo) ||
            !string.Equals(correo.Address, persona.CorreoElectronico, StringComparison.OrdinalIgnoreCase))
            yield return new(nameof(persona.CorreoElectronico), "Ingresá un correo válido.");
    }

    private static bool SoloDigitos(string texto) =>
        texto.Length > 0 && texto.All(c => c is >= '0' and <= '9');

    private static bool EsNombre(string texto, bool permitirEspacios = false) =>
        !string.IsNullOrWhiteSpace(texto) &&
        texto.Normalize(NormalizationForm.FormC).All(c => char.IsLetter(c) || (permitirEspacios && c == ' '));
}
