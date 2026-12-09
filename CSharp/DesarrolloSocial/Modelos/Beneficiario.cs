namespace DesarrolloSocial.Modelos
{
    internal class Beneficiario
    {
        public int Id { get; set; }
        public string Dni { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Domicilio { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public byte[]? Foto { get; set; }
        public int? LocalidadId { get; set; }
        public string Localidad { get; set; } = "Sin asignar";
    }

    internal record Localidad(int Id, string Nombre);
}