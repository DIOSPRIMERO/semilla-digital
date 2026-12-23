using System.Collections.Concurrent;
using System.Security.Cryptography;
using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // genera, envía y valida los códigos OTP (vencen en 1 minuto)
    public class TokenOtpManager : ITokenOtpManager
    {
        public const int SegundosVigencia = 60;
        public const string MensajeCodigoInvalido = "El código no es válido.";
        public const string MensajeCodigoUtilizado = "El código ya fue utilizado. Solicite uno nuevo.";
        public const string MensajeCodigoVencido = "El código venció. Solicite uno nuevo.";
        public const string MensajeCorreoNoEnviado = "No se pudo enviar el código. Intente de nuevo en unos minutos.";

        // S2.07: después de 3 códigos incorrectos hay que pedir uno nuevo
        public const int MaximoIntentos = 3;
        public const string MensajeIntentosAgotados = "Superó el máximo de 3 intentos. Solicite un código nuevo.";

        // el id del token se guarda aquí para no mandarlo al navegador
        // si el API se reinicia hay que pedir otro código
        private readonly ConcurrentDictionary<string, CodigoEmitido> _codigosEmitidos = new();

        private readonly ICorreoConnector _correoConnector;

        public TokenOtpManager(ICorreoConnector correoConnector)
        {
            _correoConnector = correoConnector;
        }

        public async Task EnviarCodigoAsync(CuentaAcceso cuenta, string proposito)
        {
            string codigo = GenerarCodigo();

            var tokenOtpCrud = new TokenOtpCrud();
            // la base invalida los códigos anteriores
            TokenOtp token = tokenOtpCrud.Crear(cuenta.Id, HashSeguridad.GenerarSha256(codigo), proposito, SegundosVigencia);

            _codigosEmitidos[Clave(cuenta.Id, proposito)] = new CodigoEmitido(token.Id, token.FechaExpiracion);

            bool enviado = proposito == PropositoOtp.VerificarRegistro
                ? await _correoConnector.EnviarCodigoRegistroAsync(cuenta.Correo, cuenta.Nombre, codigo)
                : await _correoConnector.EnviarCodigoRecuperacionAsync(cuenta.Correo, cuenta.Nombre, codigo);

            if (!enviado)
                throw new Exception(MensajeCorreoNoEnviado);
        }

        // S2.07: solo revisa el código, sin gastarlo, para poder pasar al paso de la contraseña
        public void ValidarCodigo(CuentaAcceso cuenta, string codigoIngresado, string proposito)
        {
            ObtenerTokenValido(cuenta, codigoIngresado, proposito);
        }

        // valida el código y activa la cuenta o cambia la contraseña
        public void ConfirmarCodigo(CuentaAcceso cuenta, string codigoIngresado, string proposito, string? claveHashNueva)
        {
            TokenOtp token = ObtenerTokenValido(cuenta, codigoIngresado, proposito);
            CodigoEmitido emitido = _codigosEmitidos[Clave(cuenta.Id, proposito)];

            var tokenOtpCrud = new TokenOtpCrud();
            string codigoHash = HashSeguridad.GenerarSha256((codigoIngresado ?? string.Empty).Trim());

            try
            {
                tokenOtpCrud.Confirmar(token.Id, cuenta.Id, proposito, codigoHash, claveHashNueva);
            }
            catch (SqlException ex) when (ex.Number == 50208)
            {
                throw new Exception(MensajeCodigoVencido);  // venció justo antes de confirmar
            }

            _codigosEmitidos[Clave(cuenta.Id, proposito)] = emitido with { EsUtilizado = true };
        }

        // revisa formato, vigencia, intentos y que el código coincida; devuelve el token de la base
        private TokenOtp ObtenerTokenValido(CuentaAcceso cuenta, string codigoIngresado, string proposito)
        {
            string codigo = (codigoIngresado ?? string.Empty).Trim();
            if (!EsFormatoCodigo(codigo))
                throw new Exception(MensajeCodigoInvalido);

            string clave = Clave(cuenta.Id, proposito);
            if (!_codigosEmitidos.TryGetValue(clave, out CodigoEmitido? emitido))
                throw new Exception(MensajeCodigoInvalido);

            if (emitido.EsUtilizado)
                throw new Exception(MensajeCodigoUtilizado);

            if (emitido.Intentos >= MaximoIntentos)
                throw new Exception(MensajeIntentosAgotados);

            if (DateTime.UtcNow >= emitido.FechaExpiracion)
                throw new Exception(MensajeCodigoVencido);

            var tokenOtpCrud = new TokenOtpCrud();
            TokenOtp? token = tokenOtpCrud.ObtenerDisponible(emitido.IdToken, cuenta.Id, proposito);
            if (token == null)
                throw new Exception(MensajeCodigoVencido);  // vencido o reemplazado

            if (!HashSeguridad.Coincide(codigo, token.CodigoHash))
            {
                // se cuenta el intento fallido
                int intentos = emitido.Intentos + 1;
                _codigosEmitidos[clave] = emitido with { Intentos = intentos };

                if (intentos >= MaximoIntentos)
                    throw new Exception(MensajeIntentosAgotados);

                int restantes = MaximoIntentos - intentos;
                if (restantes == 1)
                    throw new Exception(MensajeCodigoInvalido + " Le queda 1 intento.");
                throw new Exception(MensajeCodigoInvalido + " Le quedan " + restantes + " intentos.");
            }

            return token;
        }

        #region Metodos helpers

        // código de 6 dígitos, D6 rellena con ceros
        public static string GenerarCodigo()
        {
            return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        }

        private static bool EsFormatoCodigo(string codigo)
        {
            return codigo.Length == 6 && codigo.All(char.IsAsciiDigit);
        }

        private static string Clave(int idCuentaAcceso, string proposito)
        {
            return idCuentaAcceso + "|" + proposito;
        }

        private record CodigoEmitido(int IdToken, DateTime FechaExpiracion, bool EsUtilizado = false, int Intentos = 0);

        #endregion
    }
}
