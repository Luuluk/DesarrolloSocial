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
                ? "Completá el nombre." : "Empezá con mayúscula y seguí con minúsculas.");
        if (!EsNombre(persona.Apellido))
            yield return new(nameof(persona.Apellido), string.IsNullOrWhiteSpace(persona.Apellido)
                ? "Completá el apellido." : "Empezá con mayúscula y seguí con minúsculas.");
        if (persona.LocalidadId is null or <= 0)
            yield return new(nameof(persona.Localidad), "Elegí una localidad.");
        if (string.IsNullOrWhiteSpace(persona.Domicilio))
            yield return new(nameof(persona.Domicilio), "Completá el domicilio.");
        else if (!EsDomicilio(persona.Domicilio))
            yield return new(nameof(persona.Domicilio), "Ejemplo: San Martín 123.");
        if (persona.Telefono.Length != 10 || !SoloDigitos(persona.Telefono))
            yield return new(nameof(persona.Telefono), "Ingresá exactamente 10 dígitos.");
        if (!MailAddress.TryCreate(persona.CorreoElectronico, out var correo) ||
            !string.Equals(correo.Address, persona.CorreoElectronico, StringComparison.OrdinalIgnoreCase))
            yield return new(nameof(persona.CorreoElectronico), "Ingresá un correo válido.");
    }

    private static bool SoloDigitos(string texto) =>
        texto.Length > 0 && texto.All(c => c is >= '0' and <= '9');

    private static bool EsNombre(string texto)
    {
        string[] palabras = texto.Normalize(NormalizationForm.FormC).Split(' ');
        return char.IsUpper(texto.FirstOrDefault()) && palabras.All(palabra =>
            (palabra.Length > 0 && char.IsUpper(palabra[0]) && palabra.Skip(1).All(char.IsLower)) ||
            palabra is "de" or "del" or "la" or "las" or "los" or "y");
    }

    private static bool EsDomicilio(string texto)
    {
        bool tieneLetra = false;
        bool dentroDePalabra = false;
        foreach (char letra in texto.Normalize(NormalizationForm.FormC))
        {
            if (!char.IsLetter(letra))
            {
                dentroDePalabra = false;
                continue;
            }
            if ((!tieneLetra && !char.IsUpper(letra)) || (dentroDePalabra && !char.IsLower(letra)))
                return false;
            tieneLetra = dentroDePalabra = true;
        }
        return tieneLetra;
    }
}
