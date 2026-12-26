using System.Security.Cryptography;
using System.Text;

namespace AppLogic
{
    // claves con BCrypt; los códigos OTP (vencen en minutos) con SHA-256
    public static class HashSeguridad
    {
        public static readonly string HashRelleno = GenerarClave(Guid.NewGuid().ToString());

        public static string GenerarSha256(string texto)
        {
            ArgumentNullException.ThrowIfNull(texto);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
        }

        public static string GenerarClave(string clave)
        {
            ArgumentNullException.ThrowIfNull(clave);
            return BCrypt.Net.BCrypt.HashPassword(clave);
        }

        // compara en tiempo constante
        public static bool Coincide(string texto, string hashGuardado)
        {
            if (texto == null || string.IsNullOrEmpty(hashGuardado))
                return false;

            byte[] calculado = Encoding.UTF8.GetBytes(GenerarSha256(texto));
            byte[] guardado = Encoding.UTF8.GetBytes(hashGuardado.Trim());
            return CryptographicOperations.FixedTimeEquals(calculado, guardado);
        }

        // las cuentas creadas antes de usar BCrypt siguen entrando con su hash SHA-256
        public static bool VerificarClave(string clave, string hashGuardado)
        {
            if (string.IsNullOrEmpty(clave) || string.IsNullOrWhiteSpace(hashGuardado))
                return false;

            string hash = hashGuardado.Trim();

            if (hash.StartsWith("$2", StringComparison.Ordinal))
                return BCrypt.Net.BCrypt.Verify(clave, hash);

            return Coincide(clave, hash);
        }
    }
}
