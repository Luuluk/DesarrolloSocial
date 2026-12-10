using System.Security.Cryptography;
using DesarrolloSocial.Modelos;
using MySqlConnector;

namespace DesarrolloSocial.Datos;

internal enum ResultadoCuenta
{
    Guardada,
    UsuarioDuplicado,
    AdministradorInactivo,
    EmpleadoNoDisponible
}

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

    internal static async Task<ResultadoCuenta> GuardarAsync(
        SesionUsuario administrador, string nombre, string clave, string? rolNuevo)
    {
        if (!administrador.EsAdministrador)
            return ResultadoCuenta.AdministradorInactivo;
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 50)
            throw new ArgumentException("El usuario debe tener entre 1 y 50 caracteres.", nameof(nombre));
        if (clave.Length is < 8 or > 128)
            throw new ArgumentException("La contraseña debe tener entre 8 y 128 caracteres.", nameof(clave));
        if (rolNuevo is not (null or "Administrador" or "Empleado"))
            throw new ArgumentException("Elegí un perfil válido.", nameof(rolNuevo));

        byte[] sal = RandomNumberGenerator.GetBytes(16);
        byte[] hash = await Task.Run(() => CalcularHash(clave, sal));
        try
        {
            using var conexion = BeneficiarioRepositorio.CrearConexion();
            await conexion.OpenAsync();
            using var comando = conexion.CreateCommand();
            if (rolNuevo is not null)
            {
                comando.CommandText = """
                    INSERT INTO usuarios (nombre_usuario, rol, sal, hash_contrasena)
                    SELECT @nombre, @rol, @sal, @hash
                    FROM usuarios AS autor
                    WHERE autor.id = @autor AND autor.rol = 'Administrador' AND autor.activo = 1
                    """;
                comando.Parameters.AddWithValue("@rol", rolNuevo);
            }
            else
            {
                comando.CommandText = """
                    UPDATE usuarios AS empleado
                    JOIN usuarios AS autor
                      ON autor.id = @autor AND autor.rol = 'Administrador' AND autor.activo = 1
                    SET empleado.sal = @sal, empleado.hash_contrasena = @hash
                    WHERE empleado.nombre_usuario = @nombre
                      AND empleado.rol = 'Empleado' AND empleado.activo = 1
                    """;
            }
            comando.Parameters.AddWithValue("@autor", administrador.Id);
            comando.Parameters.AddWithValue("@nombre", nombre);
            comando.Parameters.AddWithValue("@sal", sal);
            comando.Parameters.AddWithValue("@hash", hash);
            return await comando.ExecuteNonQueryAsync() == 1
                ? ResultadoCuenta.Guardada
                : rolNuevo is null ? ResultadoCuenta.EmpleadoNoDisponible : ResultadoCuenta.AdministradorInactivo;
        }
        catch (MySqlException ex) when (ex.Number == 1062 && rolNuevo is not null)
        {
            return ResultadoCuenta.UsuarioDuplicado;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    private static byte[] CalcularHash(string clave, byte[] sal) =>
        Rfc2898DeriveBytes.Pbkdf2(clave, sal, 600000, HashAlgorithmName.SHA256, 32);
}
