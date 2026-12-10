using System.Security.Cryptography;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Datos;

internal static class UsuariosRepositorio
{
    internal static async Task<SesionUsuario?> AutenticarAsync(string nombre, string clave)
    {
        using var conexion = BeneficiarioRepositorio.CrearConexion();
        await conexion.OpenAsync();
        using var comando = new MySqlCommand("""
            SELECT id, nombre_usuario, rol, sal, hash_contrasena
            FROM usuarios
            WHERE nombre_usuario = @nombre AND activo = 1 AND rol IN ('Empleado', 'Administrador')
            """, conexion);
        comando.Parameters.AddWithValue("@nombre", nombre);
        using var lector = await comando.ExecuteReaderAsync();
        if (!await lector.ReadAsync())
            return null;

        var cuenta = new SesionUsuario(lector.GetInt32(0), lector.GetString(1), lector.GetString(2));
        byte[] sal = lector.GetFieldValue<byte[]>(3);
        byte[] guardado = lector.GetFieldValue<byte[]>(4);
        byte[] calculado = await Task.Run(() => CalcularHash(clave, sal));
        try
        {
            return CryptographicOperations.FixedTimeEquals(calculado, guardado) ? cuenta : null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(calculado);
            CryptographicOperations.ZeroMemory(guardado);
        }
    }

    internal static async Task<SesionUsuario?> BuscarEmpleadoAsync(SesionUsuario administrador, string nombre)
    {
        if (!administrador.EsAdministrador)
            return null;
        using var conexion = BeneficiarioRepositorio.CrearConexion();
        await conexion.OpenAsync();
        using var comando = new MySqlCommand("""
            SELECT empleado.id, empleado.nombre_usuario, empleado.rol
            FROM usuarios AS empleado
            JOIN usuarios AS autor
              ON autor.id = @autor AND autor.rol = 'Administrador' AND autor.activo = 1
            WHERE empleado.nombre_usuario = @nombre
              AND empleado.rol = 'Empleado' AND empleado.activo = 1
            """, conexion);
        comando.Parameters.AddWithValue("@autor", administrador.Id);
        comando.Parameters.AddWithValue("@nombre", nombre);
        using var lector = await comando.ExecuteReaderAsync();
        return await lector.ReadAsync()
            ? new SesionUsuario(lector.GetInt32(0), lector.GetString(1), lector.GetString(2))
            : null;
    }

    internal static async Task<bool> CambiarClaveEmpleadoAsync(
        SesionUsuario administrador, SesionUsuario empleado, string clave)
    {
        if (!administrador.EsAdministrador || empleado.Rol != "Empleado")
            return false;
        if (clave.Length is < 8 or > 128)
            throw new ArgumentException("La contraseña debe tener entre 8 y 128 caracteres.", nameof(clave));

        byte[] sal = RandomNumberGenerator.GetBytes(16);
        byte[] hash = await Task.Run(() => CalcularHash(clave, sal));
        try
        {
            using var conexion = BeneficiarioRepositorio.CrearConexion();
            await conexion.OpenAsync();
            using var comando = new MySqlCommand("""
                UPDATE usuarios AS empleado
                JOIN usuarios AS autor
                  ON autor.id = @autor AND autor.rol = 'Administrador' AND autor.activo = 1
                SET empleado.sal = @sal, empleado.hash_contrasena = @hash
                WHERE empleado.id = @empleado AND empleado.nombre_usuario = @nombre
                  AND empleado.rol = 'Empleado' AND empleado.activo = 1
                """, conexion);
            comando.Parameters.AddWithValue("@autor", administrador.Id);
            comando.Parameters.AddWithValue("@empleado", empleado.Id);
            comando.Parameters.AddWithValue("@nombre", empleado.Nombre);
            comando.Parameters.AddWithValue("@sal", sal);
            comando.Parameters.AddWithValue("@hash", hash);
            return await comando.ExecuteNonQueryAsync() == 1;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    private static byte[] CalcularHash(string clave, byte[] sal) =>
        Rfc2898DeriveBytes.Pbkdf2(clave, sal, 600000, HashAlgorithmName.SHA256, 32);
}
