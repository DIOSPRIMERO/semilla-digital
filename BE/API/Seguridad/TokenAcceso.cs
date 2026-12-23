using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DTO;
using Microsoft.IdentityModel.Tokens;

namespace API.Seguridad
{
    // token firmado que se entrega al iniciar sesión: lleva la cuenta y el rol
    public class TokenAcceso
    {
        public const string ClaimRol = "rol";
        private const string Emisor = "semilla-digital-api";
        private const int LargoMinimoClave = 32;
        private static readonly TimeSpan Vigencia = TimeSpan.FromHours(8);   // igual que la cookie del sitio

        private readonly SymmetricSecurityKey _clave;
        private readonly JwtSecurityTokenHandler _manejador = new() { MapInboundClaims = false };

        public TokenAcceso(IConfiguration configuracion, IWebHostEnvironment entorno)
        {
            var clave = configuracion["Seguridad:ClaveJwt"];
            if (!string.IsNullOrWhiteSpace(clave))
            {
                if (clave.Length < LargoMinimoClave)
                    throw new InvalidOperationException($"Seguridad:ClaveJwt debe tener al menos {LargoMinimoClave} caracteres.");
                _clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
            }
            else if (EsLocal(entorno))
            {
                // en desarrollo se genera una por arranque: al reiniciar el API hay que volver a iniciar sesión
                _clave = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(LargoMinimoClave));
            }
            else
            {
                throw new InvalidOperationException("Falta configurar Seguridad:ClaveJwt.");
            }
        }

        public string Generar(CuentaAcceso cuenta)
        {
            var token = new JwtSecurityToken(
                issuer: Emisor,
                audience: Emisor,
                claims: [new Claim(JwtRegisteredClaimNames.Sub, cuenta.Id.ToString()), new Claim(ClaimRol, cuenta.IdRol.ToString())],
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.Add(Vigencia),
                signingCredentials: new SigningCredentials(_clave, SecurityAlgorithms.HmacSha256));
            return _manejador.WriteToken(token);
        }

        // desarrollo o el entorno de las pruebas automáticas
        public static bool EsLocal(IWebHostEnvironment entorno)
            => entorno.IsDevelopment() || entorno.IsEnvironment("Pruebas");

        // null si el token no es válido o ya venció
        public (string IdCuenta, string IdRol)? Validar(string token)
        {
            try
            {
                var identidad = _manejador.ValidateToken(token, new TokenValidationParameters
                {
                    ValidIssuer = Emisor,
                    ValidAudience = Emisor,
                    IssuerSigningKey = _clave,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromMinutes(1)
                }, out _);

                var cuenta = identidad.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var rol = identidad.FindFirst(ClaimRol)?.Value;
                return cuenta is null || rol is null ? null : (cuenta, rol);
            }
            catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
            {
                return null;
            }
        }
    }
}
